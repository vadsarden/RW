using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RepairOrder : MonoBehaviour
{
    [SerializeField] private OrderData order;

    [Header("Робот и стенд")]
    [SerializeField] private ServiceCoverToggle cover;
    [SerializeField] private ServiceCoverToggle rearCover;
    [SerializeField] private Transform robot;
    [SerializeField] private Transform arm;
    [SerializeField] private Transform cargoBox;
    [SerializeField] private Collider testButton;
    [SerializeField] private Collider socket;
    [SerializeField] private Collider driveSocket;
    [SerializeField] private CoolerItem startCooler;
    [SerializeField] private DriveItem startDrive;
    [SerializeField] private Transform dragStopper;
    [SerializeField] private ClickDetect frontDrag;

    [Header("Интерфейс")]
    [SerializeField] private Text orderStatus;
    [SerializeField] private Text messageText;
    [SerializeField] private Text cycleText;
    [SerializeField] private StatBar heatBar;
    [SerializeField] private StatBar chargeBar;
    [SerializeField] private Text viewLabel;
    [SerializeField] private Button nextOrderButton;

    private enum Result { Success, Weak, Jerky, Overheat, Empty }

    private const float CycleSeconds = 1.6f;
    private const float LiftHeight = 0.65f;

    private BatteryData battery;
    private PowerModuleItem lastBattery;
    private Collider installedCooler;
    private DriveItem installedDrive;
    private Result result;
    private float stopLifts, stopTime;
    private bool running, completed, rearView;
    private bool measured; // стенд уже снимал показания с этим набором деталей
    private float elapsed, temperature, chargeWh;
    private Vector3 armStart, boxStart;
    private Vector3 frontPosition, frontStopperPosition;
    private Quaternion frontRotation, frontStopperRotation;
    private TutorialHints hints;

    public bool RearView => rearView;
    private CoolerData Cooling => installedCooler == null ? null : installedCooler.GetComponent<CoolerItem>().data;
    private DriveData Drive => installedDrive == null ? null : installedDrive.data;
    private float WhPerLift => battery.driveWh + (Cooling == null ? 0 : Cooling.whPerLift) + (Drive == null ? 0 : Drive.extraWhPerLift);
    private float HeatPerLift => Mathf.Max(0f, order.heatPerLift + (Drive == null ? 0 : Drive.extraHeatPerLift)
                                               - (Cooling == null ? 0 : Cooling.coolingPerLift));
    private bool Failed => result == Result.Weak || result == Result.Jerky;

    private void Start()
    {
        armStart = arm.localPosition;
        boxStart = cargoBox.localPosition;
        if (startCooler != null)
        {
            installedCooler = startCooler.GetComponent<Collider>();
            Mount(installedCooler, socket);
        }
        if (startDrive != null)
        {
            installedDrive = startDrive;
            Mount(startDrive.GetComponent<Collider>(), driveSocket);
        }
        orderStatus.text = order.title + "\n" + order.Format(order.brief);
        messageText.text = "Пуск испытания - красная кнопка у робота.";

        if (rearCover != null)
        {
            frontPosition = Camera.main.transform.position;
            frontRotation = Camera.main.transform.rotation;
            frontStopperPosition = dragStopper.position;
            frontStopperRotation = dragStopper.rotation;
            ApplyView();
        }
        if (nextOrderButton != null)
            nextOrderButton.onClick.AddListener(() => SceneManager.LoadScene(order.nextScene));
        RefreshReadings();
        StartTutorial();
    }

    // Обучение есть только в заказах с флагом tutorial. Заказ с задней крышкой
    // (охладитель) учит виду сзади, остальные - базовым действиям.
    private void StartTutorial()
    {
        if (!order.tutorial) return;
        Canvas canvas = orderStatus.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        hints = canvas.gameObject.AddComponent<TutorialHints>();
        hints.Begin(canvas, rearCover != null);
    }

    private void Update()
    {
        if (!running && lastBattery != PowerModuleItem.InstalledModule)
        {
            RefreshReadings();
            if (lastBattery != null && hints != null) hints.OnBatteryInstalled();
        }
        if (running) AdvanceTest();

        if (!Mouse.current.leftButton.wasPressedThisFrame || EventSystem.current.IsPointerOverGameObject()) return;
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (testButton.Raycast(ray, out _, 100f)) StartTest();
    }

    // ---------- Испытание ----------

    private void StartTest()
    {
        if (running || completed || frontDrag.IsDragging) return;
        if (!cover.IsClosed || (rearCover != null && !rearCover.IsClosed))
        {
            messageText.text = "Перед испытанием закрой сервисные крышки.";
            return;
        }
        if (PowerModuleItem.InstalledModule == null)
        {
            messageText.text = "Стенд: питание отсутствует. Установи батарею.";
            return;
        }
        if (driveSocket != null && installedDrive == null)
        {
            messageText.text = "Рука не двигается: привод не установлен.";
            return;
        }

        battery = PowerModuleItem.InstalledModule.data;
        measured = true;
        PlanTest();
        stopTime = stopLifts * CycleSeconds;
        running = true;
        elapsed = 0f;
        messageText.text = $"Испытание: груз {order.cargoKg} кг, подъёмов: {order.lifts}.";
        if (hints != null) hints.OnTestStarted();
    }

    // Исход считается сразу по цифрам батареи, охладителя и заказа.
    private void PlanTest()
    {
        stopLifts = 1f;
        if (battery.capacityWh == 0) { result = Result.Empty; stopLifts = 0f; return; }
        if (order.cargoKg > battery.maxKg) { result = Result.Weak; return; }
        if (order.cargoKg < battery.minKg) { result = Result.Jerky; return; }

        float energyEnd = WhPerLift > 0f ? battery.capacityWh / WhPerLift : float.PositiveInfinity;
        float thermalEnd = HeatPerLift > 0f ? (order.limitC - order.ambientC) / HeatPerLift : float.PositiveInfinity;

        if (thermalEnd <= order.lifts && thermalEnd <= energyEnd) { result = Result.Overheat; stopLifts = thermalEnd; }
        else if (energyEnd < order.lifts) { result = Result.Empty; stopLifts = energyEnd; }
        else { result = Result.Success; stopLifts = order.lifts; }
    }

    private void AdvanceTest()
    {
        if (!cover.IsClosed || (rearCover != null && !rearCover.IsClosed))
        {
            StopMotion();
            messageText.text = "Проверка прервана. Закрой крышку и запусти испытание заново.";
            return;
        }

        elapsed = Mathf.Min(elapsed + Time.deltaTime, stopTime);
        float progress = elapsed / CycleSeconds;
        float work = Failed ? 0f : progress;
        chargeWh = Mathf.Max(0f, battery.capacityWh - work * WhPerLift);
        temperature = order.ambientC + work * HeatPerLift;

        float lift = Mathf.Abs(Mathf.Sin(Mathf.PI * progress)) * LiftHeight;
        if (result == Result.Weak) lift *= 0.06f;
        else if (result == Result.Jerky && elapsed > 0.5f) lift = 0f;
        arm.localPosition = armStart + Vector3.up * lift;
        cargoBox.localPosition = boxStart + Vector3.up * lift;
        ShowReadings(work);

        if (elapsed >= stopTime) FinishTest();
    }

    private void FinishTest()
    {
        StopMotion();
        // Перегрев наступает во время подъёма, а заряд кончается после последнего полного подъёма.
        int heatLift = Mathf.Max(1, Mathf.CeilToInt(stopLifts - 0.001f));
        int emptyLift = Mathf.FloorToInt(stopLifts + 0.001f) + 1;
        switch (result)
        {
            case Result.Weak:
                messageText.text = "Рука едва оторвала ящик от стола и опустилась.";
                break;
            case Result.Jerky:
                messageText.text = "Рука резко дёрнула, и ящик сорвался.";
                break;
            case Result.Overheat:
                // В обучающем заказе вместо симптома показывается подсказка из OrderData.
                messageText.text = order.overheatHint != ""
                    ? order.Format(order.overheatHint)
                    : $"На {heatLift}-м подъёме сработала тепловая защита, робот остановился.";
                break;
            case Result.Empty:
                messageText.text = stopLifts < 0.05f
                    ? "Рука не шевельнулась: на привод не приходит питание."
                    : $"На {emptyLift}-м подъёме рука замерла: робот обесточен.";
                break;
            case Result.Success:
                completed = true;
                messageText.text = order.Format(order.successMessage, chargeWh);
                if (nextOrderButton != null && order.nextScene != "") nextOrderButton.gameObject.SetActive(true);
                return;
        }
        if (order.tutorial && order.failHint != "" && result != Result.Overheat)
            messageText.text += "\n" + order.Format(order.failHint);
    }

    private void StopMotion()
    {
        running = false;
        arm.localPosition = armStart;
        cargoBox.localPosition = boxStart;
    }

    // ---------- Показания стенда ----------

    private void RefreshReadings()
    {
        lastBattery = PowerModuleItem.InstalledModule;
        battery = lastBattery == null ? null : lastBattery.data;
        elapsed = 0f;
        temperature = order.ambientC;
        chargeWh = battery == null ? 0f : battery.capacityWh;
        measured = false;
        ShowReadings(0f);
    }

    private static readonly Color Good = new Color(0.3f, 0.8f, 0.35f);
    private static readonly Color Bad = new Color(0.9f, 0.25f, 0.2f);
    private static readonly Color Idle = new Color(0.35f, 0.35f, 0.35f);

    // Заряд стенд узнаёт только во время испытания, до этого полоска пустая.
    private void ShowReadings(float work)
    {
        int done = Mathf.Min(order.lifts, Mathf.FloorToInt(work + 0.001f));
        cycleText.text = $"Груз {order.cargoKg} кг - Подъёмы: {done} / {order.lifts}";

        float heat = (temperature - order.ambientC) / (order.limitC - order.ambientC);
        heatBar.Show(heat, $"Привод: {temperature:F0} / {order.limitC:F0} °C", Color.Lerp(Good, Bad, heat));

        if (!measured)
        {
            chargeBar.Show(0f, "Заряд: - (покажет испытание)", Idle);
            return;
        }
        float charge = battery.capacityWh > 0 ? chargeWh / battery.capacityWh : 0f;
        chargeBar.Show(charge, $"Заряд: {charge * 100f:F0} %", Color.Lerp(Bad, Good, charge));
    }

    // ---------- Тестер (вызывает ProbeTool) ----------

    // Цифры батареи, охладителя и привода видны в карточке у детали,
    // поэтому в панель сообщений пишется только замер узла робота.
    public void ShowProbeResult(Collider target)
    {
        if (target == null)
        {
            messageText.text = "Тестер. Щуп ни к чему не приложен.";
            return;
        }
        if (target.TryGetComponent(out PowerModuleItem module))
        {
            module.IsMeasured = true;
            if (hints != null) hints.OnPartMeasured();
            return;
        }
        if (target.TryGetComponent(out CoolerItem cooler))
        {
            cooler.IsMeasured = true;
            if (hints != null) hints.OnPartMeasured();
            return;
        }
        if (target.TryGetComponent(out DriveItem drive))
        {
            drive.IsMeasured = true;
            if (hints != null) hints.OnPartMeasured();
            return;
        }
        if (target.TryGetComponent(out ProbePoint point))
        {
            messageText.text = "Тестер. " + ProbeDrive(point);
            return;
        }
        messageText.text = "Тестер. Здесь нечего измерять.";
    }

    // Привод можно проверить только при рабочей батарее - сначала нужно починить питание.
    // Тестер показывает только цифры: хватит ли их на заказ, игрок считает сам.
    private string ProbeDrive(ProbePoint point)
    {
        PowerModuleItem installed = PowerModuleItem.InstalledModule;
        if (installed == null || installed.data.capacityWh == 0)
            return $"{point.label}: нет питания, замер невозможен.";
        if (driveSocket != null && installedDrive == null)
            return $"{point.label}: привод не установлен.";

        battery = installed.data;
        if (HeatPerLift <= 0f) return $"{point.label}: расход {WhPerLift:F0} Вт*ч за подъём, нагрева нет.";
        return $"{point.label}: расход {WhPerLift:F0} Вт*ч и нагрев +{HeatPerLift:F0} °C за подъём.";
    }

    // ---------- Вид сзади ----------

    public void SwitchView()
    {
        if (rearCover == null || frontDrag.IsDragging) return;
        rearView = !rearView;
        ApplyView();
        if (rearView && hints != null) hints.OnViewSwitched();
    }

    private void ApplyView()
    {
        Quaternion turn = rearView ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        Camera.main.transform.SetPositionAndRotation(robot.position + turn * (frontPosition - robot.position), turn * frontRotation);
        dragStopper.SetPositionAndRotation(robot.position + turn * (frontStopperPosition - robot.position), turn * frontStopperRotation);
        rearCover.GetComponent<Collider>().enabled = rearView;
        cover.GetComponent<Collider>().enabled = !rearView;
        viewLabel.text = rearView ? "Вид спереди" : "Вид сзади";
    }

    // ---------- Задние разъёмы: охладитель и привод (вызывает ClickDetect) ----------

    public bool TryTakePart(Collider part)
    {
        if (running) return false;
        bool isCooler = part.TryGetComponent(out CoolerItem _);
        bool isDrive = part.TryGetComponent(out DriveItem drive);
        if (!isCooler && !isDrive) return false;

        bool installed = isCooler ? part == installedCooler : drive == installedDrive;
        if (installed)
        {
            if (!rearView || !rearCover.IsFullyOpen) return false;
            if (isCooler) installedCooler = null;
            else installedDrive = null;
            RefreshReadings();
        }

        if (order.tutorial && isCooler)
        {
            bool open = rearView && rearCover.IsFullyOpen;
            messageText.text = open ? "Отпусти охладитель над разъёмом, чтобы установить, или над столом, чтобы положить."
                : "Для установки открой задний отсек. Чтобы положить охладитель, отпусти его над столом.";
        }
        return true;
    }

    public bool ReleasePart(Collider part, Ray ray, bool overUI)
    {
        bool isCooler = part.TryGetComponent(out CoolerItem _);
        Collider target = isCooler ? socket : driveSocket;
        bool occupied = isCooler ? installedCooler != null : installedDrive != null;
        string name = isCooler ? "Охладитель" : "Привод";

        bool atSocket = target != null && !overUI && rearView && rearCover.IsFullyOpen && target.Raycast(ray, out _, 100f);
        if (atSocket && !occupied)
        {
            part.transform.SetPositionAndRotation(target.transform.position, target.transform.rotation);
            if (isCooler) installedCooler = part;
            else installedDrive = part.GetComponent<DriveItem>();
            RefreshReadings();
            if (isCooler && hints != null) hints.OnCoolerInstalled();
            messageText.text = order.tutorial
                ? $"{name} установлен. Закрой заднюю крышку и повтори испытание."
                : $"{name} установлен.";
            return true;
        }
        if (atSocket) messageText.text = $"Разъём занят. Сначала сними установленный {name.ToLower()}.";
        return false;
    }

    // Деталь, которая стоит в роботе с начала заказа.
    private static void Mount(Collider part, Collider at)
    {
        part.transform.SetPositionAndRotation(at.transform.position, at.transform.rotation);
        Rigidbody body = part.attachedRigidbody;
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezeAll;
    }
}
