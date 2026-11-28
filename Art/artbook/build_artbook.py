# Сборка артбука robtail из шаблона: картинки вместо заглушек + подписи.
# Запуск: python build_artbook.py  (нужен python-pptx). Шаблон не меняется, результат — рядом с ним.
from pptx import Presentation
from pptx.util import Emu
import os, json, copy

D = r"C:\Users\FOLNI\Desktop\Robtail"
TPL = os.path.join(D, "robtail_ТалантIDКоманды_Артбук_Шаблон.pptx")
OUT = os.path.join(D, "robtail_54064_Артбук.pptx")
SL = r"C:\Users\FOLNI\RobotWorkshop\Art\artbook\slots"

P = {(int(k.split("|")[0]), k.split("|")[1]): v
     for k, v in json.load(open(os.path.join(SL, "map.json"), encoding="utf-8")).items()}
prs = Presentation(TPL)
slides = list(prs.slides)


def get(i, n):
    for sh in slides[i - 1].shapes:
        if sh.name == n:
            return sh
    raise KeyError((i, n))


def set_text(sh_or_i, n=None, lines=None):
    sh = get(sh_or_i, n) if n is not None else sh_or_i
    tf = sh.text_frame
    if isinstance(lines, str):
        lines = [lines]
    paras = list(tf.paragraphs)
    while len(paras) < len(lines):
        paras[-1]._p.addnext(copy.deepcopy(paras[-1]._p))
        paras = list(tf.paragraphs)
    for p in paras[len(lines):]:
        p._p.getparent().remove(p._p)
    for p, text in zip(tf.paragraphs, lines):
        if not p.runs:
            p.text = text
            continue
        p.runs[0].text = text
        for r in p.runs[1:]:
            r._r.getparent().remove(r._r)


def remove(i, n):
    sh = get(i, n)
    sh._element.getparent().remove(sh._element)


def label_copy(i, src, name, left, top, text):
    """Копия подписи шаблона (тот же стиль) в новом месте."""
    sh = get(i, src)
    el = copy.deepcopy(sh._element)
    sh._element.addnext(el)
    new = [s for s in slides[i - 1].shapes if s._element is el][0]
    new.name = name
    new.left, new.top = Emu(left), Emu(top)
    set_text(new, lines=text)
    return new


# 1. картинки на место заглушек (с сохранением порядка слоёв)
for (i, n), img in P.items():
    sh = get(i, n)
    tree = sh._element.getparent()
    idx = list(tree).index(sh._element)
    pic = slides[i - 1].shapes.add_picture(img, sh.left, sh.top, sh.width, sh.height)
    pic.name = n + "-image"
    tree.remove(pic._element)
    tree.insert(idx, pic._element)
    tree.remove(sh._element)

# 2. подписи
set_text(1, "cover-team", "Команда «Погребек»  ·  TalentID команды: 54064")
set_text(1, "cover-delivery-note", ["Игра о диагностике и ремонте робота RT-08.",
                                    "Кей-арт — рендер той же мастерской, что и в игре (Blender)."])
set_text(2, "narrative-caption-0", "Гараж-мастерская: тёплая лампа над верстаком, инструменты на стене и закат за окном. "
                                   "Сюда привозят сломанных рабочих роботов.")
set_text(2, "narrative-caption-1", "«Жаркий цех»: на 4-м подъёме привод нагрелся до 80 °C и сработала защита. "
                                   "Причину игрок ищет сам — по стенду и тестеру.")
ov = get(3, "scene-overview-label")
a1, a2 = get(3, "scene-angle-1-image"), get(3, "scene-angle-2-image")
label_copy(3, "scene-overview-label", "scene-angle-1-label", a1.left, ov.top, "ВИД СПЕРЕДИ · РАБОЧЕЕ МЕСТО")
gap = a2.top - (a1.top + a1.height)
a2.top = a2.top + int(gap * 0.0)
label_copy(3, "scene-overview-label", "scene-angle-2-label", a2.left, a2.top - (a1.top - ov.top), "ВИД СЗАДИ · ЗАДНИЙ ОТСЕК")
set_text(3, "scene-legend-copy", "Робот в центре верстака, запчасти справа, тестер и кнопка испытания слева. "
                                 "Камера переключается: спереди — отсек батареи, сзади — охлаждение и привод.")
set_text(3, "scene-light-note", "Тёплая лампа выделяет верстак, интерактивные детали яркие, декор приглушён.")
set_text(4, "object-caption-0", "RT-08 — грузовой робот на гусеницах: спереди отсек батареи, сзади разъёмы охладителя "
                                "и привода, справа подъёмная рука.")
set_text(4, "object-caption-1", "Все батареи выглядят одинаково: заряд и рабочий груз видны только после замера тестером.")
set_text(4, "object-caption-2", "Тестер снимает показания с деталей и руки робота, красная кнопка запускает испытание.")
set_text(4, "object-caption-3", "Радио, банки с винтами, перфопанель — приглушённый декор, на клик не реагирует.")
set_text(5, "character-main-label", "ГЕРОЙ · РОБОТ RT-08")
set_text(5, "character-main-caption", "Добродушный трудяга-погрузчик: лицо-экран, жёлтый корпус, рабочая рука на мачте "
                                      "и маленькая рука-помощник.")
set_text(5, "character-analog-label-0", "СОСТОЯНИЕ 01 · ОТКРЫТ ОТСЕК ПИТАНИЯ")
set_text(5, "character-analog-caption-0", "Передняя крышка снята: батарею можно проверить тестером и заменить.")
set_text(5, "character-analog-label-1", "СОСТОЯНИЕ 02 · ОТКРЫТ ЗАДНИЙ ОТСЕК")
set_text(5, "character-analog-caption-1", "Задняя крышка снята: видны охладитель и привод руки, их меняют сзади.")
set_text(5, "character-state-note", "Герой в игре один — робот RT-08, поэтому справа показаны два его значимых "
                                    "состояния во время ремонта.")
set_text(6, "mechanic-caption-0", ["Тест со стартовой батареей:", "рука дёрнулась, ящик сорвался."])
set_text(6, "mechanic-caption-1", ["Тестер на запасной батарее:", "заряд 24 Вт·ч, груз 0–10 кг."])
set_text(6, "mechanic-caption-2", ["Батарея заменена:", "ящик поднят, заказ выполнен."])
remove(7, "ui-state-available-text")
remove(7, "ui-state-selected-text")
set_text(7, "ui-state-explain", "Тестер — интерактивный элемент. Слева обычный, справа подсвечен: игра подсказывает "
                                "следующий шаг в обучении.")

prs.save(OUT)
print("saved", OUT)
