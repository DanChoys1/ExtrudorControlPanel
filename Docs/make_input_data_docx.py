# -*- coding: utf-8 -*-
"""Генерация Word-документа с входными данными Scen1 / ScenDual3."""

from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

OUT = r'Docs/Experiment_MVUL/input_data.docx'

# ----------------------------------------------------------------------------
# Данные
# ----------------------------------------------------------------------------

SCEN1_DATA = [
    ("Name", "Наименование сценария", "Scen1"),
    ("Time", "Время обучения, мин", "30"),
    ("G0", "Заданная производительность экструдера, кг/ч", "40"),
    ("Brand", "Марка экструдера", "Extruder1"),
    ("Model", "Модель экструдера", "Одношнековая"),
    ("ExtruderType", "Тип экструдера (БД)", "Одношнековый"),
    ("Film", "Наименование плёнки", "Film1"),
    ("Polymer", "Полимер", "Polymer1"),
    ("Id_max (MVUL_max)", "Максимальный индекс термодеструкции экструдата, %", "100"),
    ("Fs_max", "Максимальная доля твёрдой фазы в экструдате", "4"),
    ("Is0 (SSDS0)", "Суммарная среднемассовая деформация сдвига (SSDS)", "2000"),
    ("MaxDelE", "Максимальное цветовое отклонение (БД, для цветовых расчётов)", "10"),
]

SCEN1_SCREW = [
    ("N (N_)", "Частота вращения, об/мин", "10"),
    ("Lam_scr (Lam_s)", "Теплопроводность материала шнека, Вт/(м·°C)", "12,7"),
    ("Variant (Var_Tscr)", "Способ задания температуры", "2"),
    ("T_screw (T_scr)", "Температура шнека, °C", "90*"),
    ("Delta_s (Del_s)", "Толщина теплопередающей стенки шнека, мм", "10*"),
    ("Al_med (Al_W_s)", "Коэффициент теплоотдачи теплоносителя, Вт/(м²·°C)", "1*"),
    ("T_med (T_W_s)", "Температура теплоносителя в полости шнека, °C", "120*"),
    ("a_med (a_W)", "Температуропроводность теплоносителя, м²/с·10⁸", "2E-05*"),
    ("Lam_med (Lam_W)", "Теплопроводность теплоносителя, Вт/(м·°C)", "0,026*"),
    ("Q_med (Q_W_s)", "Объёмный расход теплоносителя, дм³/мин", "2*"),
    ("n_Integr", "Число шагов/циклов интегрирования вдоль шнека", "200"),
]

SCEN1_SCREW_ELEMENTS = [
    ("Type (S_Type / Flights)", "Наличие нарезки (1 — с нарезкой, 2 — гладкий)", "1", "1", "2"),
    ("D_start (D_st)", "Внутренний диаметр корпуса в начале элемента, мм", "90", "90", "90"),
    ("D_final (D_fin)", "Внутренний диаметр корпуса в конце элемента, мм", "90", "90", "90"),
    ("L (L_sect)", "Длина, мм", "450", "350", "100"),
    ("H_start (H_st)", "Глубина канала на входе, мм", "12", "5", "6"),
    ("H_final (H_fin)", "Глубина канала на выходе, мм", "5", "5", "6"),
    ("R_or_L", "Тип нарезки (1 — правосторонняя, 0 — не задано)", "1", "1", "1"),
    ("i (n_Line)", "Число заходов нарезки", "1", "1", "0"),
    ("Step (step_)", "Шаг нарезки, мм", "90", "90", "0"),
    ("e_start (e_st)", "Толщина витков нарезки в начале, мм", "15", "15", "0"),
    ("e_final (e_fin)", "Толщина витков нарезки в конце, мм", "15", "15", "0"),
    ("delta", "Радиальный зазор между корпусом и нарезкой, мм", "0,05", "0,1", "0"),
    ("Angle (d_Fi)", "Угол поворота", "0", "0", "0"),
    ("W_cut (W_a)", "Общая ширина осевых прорезей в нарезке, мм", "0", "0", "0"),
    ("k_integer (n_cykle)", "Количество шагов расчёта по длине элемента", "0", "4", "20"),
]

SCEN1_BARREL = [
    ("Name", "Наименование корпуса", "Barrel1"),
    ("Lam_bar (Lam_k)", "Теплопроводность материала корпуса, Вт/(м·°C)", "12,7"),
]

SCEN1_BARREL_SECTIONS = [
    ("Name", "Наименование зоны", "Element1", "Elem2"),
    ("Var_T", "Способ задания температуры", "1", "1"),
    ("L (L_sec)", "Длина, мм", "450", "480"),
    ("Delta (Del_k_)", "Толщина теплопередающей стенки, мм", "10", "10"),
    ("Tb (T_W_k_)", "Температура зоны, °C", "190", "150"),
    ("Al (Al_W_k_)", "Коэффициент теплоотдачи к теплоносителю, Вт/(м²·°C)", "0", "0"),
    ("a (a_W_k_)", "Температуропроводность, м²/с·10⁸", "0", "0"),
    ("Lam (Lam_W_k_)", "Теплопроводность теплоносителя, Вт/(м·°C)", "0", "0"),
    ("Q (Q_W_k_)", "Расход потока теплоносителя, дм³/мин", "0", "0"),
]

SCEN1_DIE = [
    ("Name", "Наименование головки", "Die1"),
]

SCEN1_DIE_SECTIONS = [
    ("CrossSect (PRIZNAK)", "Вид канала на участке (1 — круглый, 2 — кольцевой)", "1", "1", "2", "2"),
    ("D_start (D_st)", "Наружный диаметр на входе, мм", "60", "10", "12", "20"),
    ("D_final (D_fin)", "Наружный диаметр на выходе, мм", "10", "10", "20", "20"),
    ("L (L_sect)", "Длина, мм", "80", "10", "50", "20"),
    ("T_st", "Температура наружной стенки, °C", "120", "120", "120", "120"),
    ("k_integer (n_cykle)", "Количество шагов расчёта в пределах участка", "40", "10", "50", "20"),
    ("D_VH_st (D_B_st)", "Внутренний диаметр на входе, мм", "0", "89", "4", "14"),
    ("D_VH_fn (D_B_fin)", "Внутренний диаметр на выходе, мм", "0", "4", "14", "14"),
]

SCEN1_POLYMER = [
    ("T0", "Температура приведения, °C", "135"),
    ("Mu0", "Коэффициент консистенции при T = T0, кПа·сⁿ", "10"),
    ("B", "Степень влияния температуры на вязкость расплава, °C⁻¹", "0,01"),
    ("n", "Индекс течения", "0,505"),
    ("Ro", "Плотность расплава полимера, кг/м³", "980"),
    ("Ro_gr", "Плотность гранулированного полимера, кг/м³", "650"),
    ("T_melt", "Температура плавления, °C", "110"),
    ("K_melt", "Удельная теплота плавления, Дж/м³", "0"),
    ("a", "Температуропроводность, м²/с·10⁸", "8"),
    ("Lambda", "Теплопроводность, Вт/(м·°C)", "0,16"),
    ("T_start", "Температура полимера на входе в экструдер, °C", "50"),
    ("Alpha_b", "Коэффициент теплоотдачи к корпусу, Вт/(м²·°C)", "100"),
    ("Alpha_s", "Коэффициент теплоотдачи к шнеку, Вт/(м²·°C)", "100"),
    ("T_ini", "Температура начала вулканизации, °C", "30"),
    ("T_eqv", "Температура эквивалентного режима вулканизации, °C", "151"),
    ("t_in_eq", "Индукционное эквивалентное время вулканизации, с", "40"),
    ("t_op_eq", "Оптимальное эквивалентное время вулканизации, с", "540"),
]

SCEN1_DOP = [
    ("Qmin/Qd (Alfa_min)", "Минимальный относительный расход полимера", "0,5"),
    ("Qmax/Qd (Alfa_max)", "Максимальный относительный расход полимера", "0,95"),
    ("nStep (n_Alfa)", "Количество шагов по относительному расходу", "10"),
]

SCEN1_FLUX = [
    ("N_Alpha (N)", "Число сопряжённых материальных слоёв потока", "14"),
    ("N_r/R (iR)", "Число шагов по r/R в интервале 0 ≤ r/R ≤ 1", "28"),
    ("k1_Alph (AH)", "Коэффициент неравномерности шага по α от 0 до 0,5", "1,04"),
    ("k2_Alph (AB)", "Коэффициент неравномерности шага по α от 0,5 до 1", "1,02"),
    ("k1_r/R (kH)", "Коэффициент неравномерности шага по r/R от 0 до 0,5", "1,02"),
    ("k2_r/R (kB)", "Коэффициент неравномерности шага по r/R от 0,5 до 1", "1,01"),
]

SCENDUAL3_DATA = [
    ("Name", "Наименование сценария", "ScenDual3"),
    ("Time", "Время обучения, мин", "30"),
    ("G0", "Заданная производительность экструдера, кг/ч", "50"),
    ("Brand", "Марка экструдера", "ExtruderDual2"),
    ("Model", "Модель экструдера", "Двухшнековая"),
    ("ExtruderType", "Тип экструдера (БД)", "Двухшнековый"),
    ("Film", "Наименование плёнки", "FilmDual1"),
    ("Polymer", "Полимер", "PolymerDual1"),
    ("Id_max (MVUL_max)", "Максимальный индекс термодеструкции экструдата, %", "100"),
    ("Fs_max", "Максимальная доля твёрдой фазы в экструдате", "0,1"),
    ("Is0 (SSDS0)", "Суммарная среднемассовая деформация сдвига (SSDS)", "0"),
    ("MaxDelE", "Максимальное цветовое отклонение (БД, для цветовых расчётов)", "10"),
]

SCENDUAL3_SCREW = [
    ("N (N_)", "Частота вращения, об/мин", "10", "10 (общее)"),
    ("Lam_scr (Lam_s)", "Теплопроводность материала шнека, Вт/(м·°C)", "45,4", "45,4 (общее)"),
    ("Variant (Var_Tscr)", "Способ задания температуры", "—", "—"),
    ("T_screw (T_scr)", "Температура шнека, °C", "0", "0 (общее)"),
    ("Delta_s (Del_s)", "Толщина теплопередающей стенки шнека, мм", "10", "10"),
    ("Al_med (Al_W_s)", "Коэффициент теплоотдачи теплоносителя, Вт/(м²·°C)", "0,1", "0,1"),
    ("T_med (T_W_s)", "Температура теплоносителя в полости шнека, °C", "90", "90"),
    ("a_med (a_W)", "Температуропроводность теплоносителя, м²/с·10⁸", "2E-05", "2E-05"),
    ("Lam_med (Lam_W)", "Теплопроводность теплоносителя, Вт/(м·°C)", "0,026", "0,026"),
    ("Q_med (Q_W_s)", "Объёмный расход теплоносителя, дм³/мин", "2", "2"),
    ("n_Integr", "Число шагов/циклов интегрирования вдоль шнека", "250", "250 (общее)"),
]

SCENDUAL3_SCREW1_ELEMENTS = [
    ("Type (S_Type)", "Тип секции", "1", "1", "2"),
    ("Monolit", "Признак монолитности (1) или рыхлости (0)", "1", "1", "1"),
    ("i (n_Line)", "Число заходов нарезки", "1", "1", "0"),
    ("D_start (D_st)", "Внутренний диаметр корпуса в начале секции, мм", "90", "90", "90"),
    ("D_final (D_fin)", "Внутренний диаметр корпуса в конце секции, мм", "90", "90", "60"),
    ("L (L_sect)", "Длина секции, мм", "700", "200", "100"),
    ("Step (step_)", "Шаг нарезки, мм", "90", "80", "0"),
    ("H_start (H_st)", "Глубина канала в начале секции, мм", "12", "10", "10"),
    ("H_final (H_fin)", "Глубина канала в конце секции, мм", "10", "10", "8"),
    ("e_start (e_st)", "Толщина гребня нарезки в начале секции, мм", "15", "15", "0"),
    ("e_final (e_fin)", "Толщина гребня нарезки в конце секции, мм", "15", "15", "0"),
    ("delta", "Радиальный зазор, мм", "0,1", "0,01", "0"),
    ("W_cut (W_a)", "Ширина прорези в нарезке, мм", "3", "0", "0"),
]

SCENDUAL3_SCREW2_ELEMENTS = [
    ("Type (S_Type)", "Тип секции", "1", "1", "2"),
    ("Monolit", "Признак монолитности (1) или рыхлости (0)", "1", "1", "1"),
    ("i (n_Line)", "Число заходов нарезки", "1", "1", "0"),
    ("D_start (D_st)", "Внутренний диаметр корпуса в начале секции, мм", "90", "90", "90"),
    ("D_final (D_fin)", "Внутренний диаметр корпуса в конце секции, мм", "90", "90", "60"),
    ("L (L_sect)", "Длина секции, мм", "700", "200", "100"),
    ("Step (step_)", "Шаг нарезки, мм", "90", "80", "0"),
    ("H_start (H_st)", "Глубина канала в начале секции, мм", "16", "10", "10"),
    ("H_final (H_fin)", "Глубина канала в конце секции, мм", "10", "10", "8"),
    ("e_start (e_st)", "Толщина гребня нарезки в начале секции, мм", "12", "12", "0"),
    ("e_final (e_fin)", "Толщина гребня нарезки в конце секции, мм", "12", "12", "0"),
    ("delta", "Радиальный зазор, мм", "0,1", "0,01", "0"),
    ("W_cut (W_a)", "Ширина прорези в нарезке, мм", "3", "0", "0"),
]

SCENDUAL3_BARREL = [
    ("Name", "Наименование корпуса", "BarrelDual1"),
    ("Lam_bar (Lam_k)", "Теплопроводность материала корпуса, Вт/(м·°C)", "45,4"),
]

SCENDUAL3_BARREL_SECTIONS = [
    ("Name", "Наименование зоны", "CylinderDual1", "CylinderDual2"),
    ("Var_T", "Способ задания температуры", "—", "—"),
    ("L (L_sec)", "Длина, мм", "600", "430"),
    ("Delta (Del_k_)", "Толщина теплопередающей стенки, мм", "15", "15"),
    ("Tb / T (T_W_k_)", "Температура зоны/корпуса, °C", "90", "90"),
    ("Al (Al_W_k_)", "Коэффициент теплоотдачи к теплоносителю, Вт/(м²·°C)", "350", "350"),
    ("a (a_W_k_)", "Температуропроводность, м²/с·10⁸", "1,4E-07", "1,4E-07"),
    ("Lam (Lam_W_k_)", "Теплопроводность теплоносителя, Вт/(м·°C)", "0,6", "0,6"),
    ("Q (Q_W_k_)", "Расход потока теплоносителя, дм³/мин", "2", "2"),
]

SCENDUAL3_DIE = [
    ("Name", "Наименование головки", "DieDual2"),
]

SCENDUAL3_DIE_SECTIONS = [
    ("k_integer (n_cykle)", "Число циклов интегрирования в пределах секции", "150", "25"),
    ("L (L_sect)", "Длина участка, мм", "300", "50"),
    ("W_start (W_st)", "Ширина канала в начале секции, мм", "80", "100"),
    ("W_final (W_fin)", "Ширина канала в конце секции, мм", "100", "100"),
    ("H_start (H_st)", "Высота канала в начале секции, мм", "80", "8"),
    ("H_final (H_fin)", "Высота канала в конце секции, мм", "8", "8"),
    ("T_up", "Температура верхней стенки канала, °C", "90", "90"),
    ("T_dn", "Температура нижней стенки канала, °C", "90", "90"),
]

SCENDUAL3_POLYMER = [
    ("T0", "Температура приведения, °C", "90"),
    ("Mu0", "Коэффициент консистенции при T = T0, кПа·сⁿ", "90"),
    ("B", "Степень влияния температуры на вязкость расплава, °C⁻¹", "0,02"),
    ("n", "Индекс течения", "0,15"),
    ("Ro", "Плотность расплава полимера, кг/м³", "1250"),
    ("T_start", "Температура полимера на входе в экструдер, °C", "60"),
    ("a", "Температуропроводность, м²/с", "1,8E-07"),
    ("Lambda", "Теплопроводность, Вт/(м·°C)", "0,24"),
    ("Alpha_b", "Коэффициент теплоотдачи к корпусу, Вт/(м²·°C)", "100"),
    ("Alpha_s", "Коэффициент теплоотдачи к шнеку, Вт/(м²·°C)", "100"),
    ("T_ini", "Температура начала вулканизации, °C", "30"),
    ("T_eqv", "Температура эквивалентного режима вулканизации, °C", "151"),
    ("t_in_eq", "Индукционное эквивалентное время вулканизации, с", "40"),
    ("t_op_eq", "Оптимальное эквивалентное время вулканизации, с", "540"),
]

SCENDUAL3_DOP = [
    ("Qmin/Qb (Alfa_min)", "Минимальный относительный расход материала", "0,65"),
    ("Qmax/Qb (Alfa_max)", "Максимальный относительный расход материала", "0,85"),
    ("nStep (n_Alfa)", "Число шагов по относительному расходу", "2"),
    ("k_V_air", "Объёмная доля пустот (рыхлость)", "0"),
]

SCENDUAL3_FLUX = [
    ("N_Alpha (N)", "Число сопряжённых материальных слоёв потока", "20"),
    ("N_r/R (iR)", "Число шагов по r/R в интервале 0 ≤ r/R ≤ 1", "30"),
    ("k_Alph (k_Al)", "Коэффициент неравномерности шага по α от 0 до 1", "1,2"),
    ("k_r/R (k_R)", "Коэффициент неравномерности шага по r/R от 0 до 1", "1,1"),
]

# ----------------------------------------------------------------------------
# Оформление
# ----------------------------------------------------------------------------

doc = Document()

# Поля страницы
for section in doc.sections:
    section.top_margin = Cm(1.8)
    section.bottom_margin = Cm(1.8)
    section.left_margin = Cm(2.0)
    section.right_margin = Cm(2.0)

# Базовый стиль
normal = doc.styles['Normal']
normal.font.name = 'Times New Roman'
normal.font.size = Pt(10.5)
normal._element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')

# Свойства документа
doc.core_properties.title = 'Входные данные сценариев Scen1 и ScenDual3'
doc.core_properties.author = 'Даниил Азаров'
doc.core_properties.subject = 'Вычислительный эксперимент: входные данные одношнекового и двухшнекового экструдеров'


def set_run_font(run, size=9, bold=False, italic=False, color=None):
    run.font.name = 'Times New Roman'
    run._element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
    run.font.size = Pt(size)
    run.bold = bold
    run.italic = italic
    if color is not None:
        run.font.color.rgb = color


def shade_cell(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement('w:shd')
    shd.set(qn('w:val'), 'clear')
    shd.set(qn('w:color'), 'auto')
    shd.set(qn('w:fill'), fill)
    tc_pr.append(shd)


def set_repeat_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement('w:tblHeader')
    tbl_header.set(qn('w:val'), 'true')
    tr_pr.append(tbl_header)


def prevent_row_split(row):
    tr_pr = row._tr.get_or_add_trPr()
    cant_split = OxmlElement('w:cantSplit')
    tr_pr.append(cant_split)


def set_cell_margins(table, top=40, start=80, bottom=40, end=80):
    tbl_pr = table._tbl.tblPr
    mar = OxmlElement('w:tblCellMar')
    for tag, val in (('w:top', top), ('w:start', start), ('w:bottom', bottom), ('w:end', end)):
        node = OxmlElement(tag)
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        mar.append(node)
    tbl_pr.append(mar)


def add_caption(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    set_run_font(r, size=10, bold=True, color=RGBColor(0x1F, 0x3B, 0x63))
    return p


def add_note(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(6)
    r = p.add_run(text)
    set_run_font(r, size=8.5, italic=True, color=RGBColor(0x40, 0x40, 0x40))
    return p


def add_table(doc, headers, rows, widths, font_size=9, value_align=WD_ALIGN_PARAGRAPH.CENTER,
              keep_together=True):
    table = doc.add_table(rows=1, cols=len(headers))
    table.style = 'Table Grid'
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    set_cell_margins(table)

    header_row = table.rows[0]
    set_repeat_header(header_row)
    prevent_row_split(header_row)

    for idx, (cell, text) in enumerate(zip(header_row.cells, headers)):
        cell.width = Cm(widths[idx])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        shade_cell(cell, 'D9E2F3')
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r = p.add_run(text)
        set_run_font(r, size=font_size, bold=True)

    for row_idx, row in enumerate(rows):
        tr = table.add_row()
        prevent_row_split(tr)
        for idx, (cell, text) in enumerate(zip(tr.cells, row)):
            cell.width = Cm(widths[idx])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            if row_idx % 2 == 1:
                shade_cell(cell, 'F2F6FC')
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT if idx < 2 else value_align
            r = p.add_run(str(text))
            set_run_font(r, size=font_size, bold=False)

    if keep_together:
        # Не разрывать таблицу между страницами: все строки, кроме последней,
        # держатся вместе со следующей.
        for row in table.rows[:-1]:
            for cell in row.cells:
                for paragraph in cell.paragraphs:
                    paragraph.paragraph_format.keep_with_next = True

    # Небольшой отступ после таблицы
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(2)
    return table


def three_col(doc, caption, rows, note=None):
    add_caption(doc, caption)
    add_table(doc, ['Обозначение', 'Описание', 'Значение'], rows,
              widths=[4.6, 9.0, 3.4], font_size=9)
    if note:
        add_note(doc, note)


def add_page_number_footer(doc):
    section = doc.sections[0]
    footer = section.footer
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER

    run = p.add_run()
    set_run_font(run, size=8)
    fld_begin = OxmlElement('w:fldChar')
    fld_begin.set(qn('w:fldCharType'), 'begin')
    instr = OxmlElement('w:instrText')
    instr.set(qn('xml:space'), 'preserve')
    instr.text = ' PAGE '
    fld_end = OxmlElement('w:fldChar')
    fld_end.set(qn('w:fldCharType'), 'end')
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_end)


# ----------------------------------------------------------------------------
# Титул и вводная часть
# ----------------------------------------------------------------------------

title = doc.add_paragraph()
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
title.paragraph_format.space_after = Pt(6)
r = title.add_run('Входные данные сценариев Scen1 и ScenDual3')
set_run_font(r, size=16, bold=True, color=RGBColor(0x1F, 0x3B, 0x63))

subtitle = doc.add_paragraph()
subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
subtitle.paragraph_format.space_after = Pt(12)
r = subtitle.add_run('Одношнековый и двухшнековый экструдеры: таблицы по структурным блокам формы')
set_run_font(r, size=10.5, italic=True, color=RGBColor(0x40, 0x40, 0x40))

intro = (
    'Значения соответствуют выбранным в сценариях объектам. Для Scen1: Extruder1 (одношнековый), '
    'Screw1, Barrel1, Die1, Film1, Polymer1. Для ScenDual3: ExtruderDual2 (двухшнековый), '
    'ScrewDual1 + ScrewDual_a2, BarrelDual1, DieDual2, FilmDual1, PolymerDual1. '
    'Обозначения и описания взяты из формы приложения. В ходе вычислительного эксперимента '
    'из этих данных изменялись только частота вращения шнека N и температуры зон корпуса Tb1, Tb2; '
    'значения по шагам эксперимента приведены в отчёте (report.md, таблицы 1.2 и 2.2).'
)
p = doc.add_paragraph()
p.paragraph_format.space_after = Pt(4)
r = p.add_run(intro)
set_run_font(r, size=10)

add_note(doc, 'Обозначения: «—» — параметр в данной модели не используется; «*» — поле скрыто '
              'в одношнековой форме при Variant = 2, но значение присутствует в данных сценария. '
              'Числовые коды: CrossSect: 1 — круглый, 2 — кольцевой; Type/Flights: 1 — с нарезкой, '
              '2 — гладкий; R_or_L: 1 — правосторонняя, 0 — не задано/гладкая; Monolit: 1 — монолитный, 0 — рыхлый.')

# ----------------------------------------------------------------------------
# Часть 1. Одношнековый
# ----------------------------------------------------------------------------

h = doc.add_heading('1. Одношнековый экструдер — Scen1', level=1)
for run in h.runs:
    set_run_font(run, size=14, bold=True, color=RGBColor(0x1F, 0x3B, 0x63))
h.paragraph_format.space_before = Pt(14)
h.paragraph_format.space_after = Pt(4)

three_col(doc, 'Таблица 1 — Data: общие данные сценария и экструдера (Scen1)', SCEN1_DATA)
three_col(doc, 'Таблица 2 — Screw: данные шнека (Scen1, Screw1)', SCEN1_SCREW,
          '«*» — поля T_screw, Delta_s, Al_med, T_med, a_med, Lam_med, Q_med скрыты в форме '
          'при Variant = 2, но заданы в данных сценария.')

add_caption(doc, 'Таблица 3 — Screw elements: элементы шнека (Scen1, Screw1)')
add_table(doc, ['Параметр', 'Описание', 'Элемент 1', 'Элемент 2', 'Элемент 3'],
          SCEN1_SCREW_ELEMENTS, widths=[3.6, 5.4, 2.7, 2.7, 2.6], font_size=8.8)
add_note(doc, 'Type/Flights: 1 — с нарезкой, 2 — гладкий; R_or_L: 1 — правосторонняя, 0 — не задано.')

three_col(doc, 'Таблица 4 — Barrel: корпус (Scen1, Barrel1)', SCEN1_BARREL)

add_caption(doc, 'Таблица 5 — Barrel sections: тепловые зоны (Scen1, Barrel1)')
add_table(doc, ['Параметр', 'Описание', 'Зона 1', 'Зона 2'],
          SCEN1_BARREL_SECTIONS, widths=[4.0, 8.0, 2.5, 2.5], font_size=9)
add_note(doc, 'При Var_T = 1 температуры зон задаются непосредственно, поэтому Al, a, Lam, Q равны нулю.')

three_col(doc, 'Таблица 6 — Die: формующая головка (Scen1, Die1)', SCEN1_DIE)

add_caption(doc, 'Таблица 7 — Die sections: участки канала головки (Scen1, Die1)')
add_table(doc, ['Параметр', 'Описание', 'Участок 1', 'Участок 2', 'Участок 3', 'Участок 4'],
          SCEN1_DIE_SECTIONS, widths=[3.0, 5.0, 2.25, 2.25, 2.25, 2.25], font_size=8.6)
add_note(doc, 'CrossSect: 1 — круглый, 2 — кольцевой.')

three_col(doc, 'Таблица 8 — Polymer: полимер (Scen1, Polymer1)', SCEN1_POLYMER,
          'Значение a приведено как в форме: для Polymer1 используется масштаб ·10⁻⁸ м²/с (значение 8).')

doc.add_page_break()
three_col(doc, 'Таблица 9 — DOP_DATA: параметры относительного расхода (Scen1)', SCEN1_DOP)
three_col(doc, 'Таблица 10 — FluxData: параметры численного интегрирования (Scen1)', SCEN1_FLUX)

# ----------------------------------------------------------------------------
# Часть 2. Двухшнековый
# ----------------------------------------------------------------------------

doc.add_page_break()

h = doc.add_heading('2. Двухшнековый экструдер — ScenDual3', level=1)
for run in h.runs:
    set_run_font(run, size=14, bold=True, color=RGBColor(0x1F, 0x3B, 0x63))
h.paragraph_format.space_before = Pt(6)
h.paragraph_format.space_after = Pt(4)

three_col(doc, 'Таблица 11 — Data: общие данные сценария и экструдера (ScenDual3)', SCENDUAL3_DATA)

add_caption(doc, 'Таблица 12 — Screw: данные шнеков (ScenDual3, ScrewDual1 + ScrewDual_a2)')
add_table(doc, ['Обозначение', 'Описание', 'Шнек 1', 'Шнек 2'],
          SCENDUAL3_SCREW, widths=[4.0, 7.0, 3.0, 3.0], font_size=9)
add_note(doc, 'Общие параметры шнеков (N, Lam_scr, T_screw, n_Integr) задаются в блоке «Шнек 1»; '
              'в блоке «Шнек 2» отображаются только параметры теплоносителя (в БД — с суффиксом _a).')

add_caption(doc, 'Таблица 13 — Screw elements: элементы шнека 1 (ScenDual3, ScrewDual1)')
add_table(doc, ['Параметр', 'Описание', 'Элемент 1', 'Элемент 2', 'Элемент 3'],
          SCENDUAL3_SCREW1_ELEMENTS, widths=[3.6, 5.4, 2.7, 2.7, 2.6], font_size=8.8)
add_note(doc, 'Type: 1 — с нарезкой, 2 — гладкая секция; Monolit: 1 — монолитный, 0 — рыхлый.')

add_caption(doc, 'Таблица 14 — Screw elements: элементы шнека 2 (ScenDual3, ScrewDual_a2)')
add_table(doc, ['Параметр', 'Описание', 'Элемент 1', 'Элемент 2', 'Элемент 3'],
          SCENDUAL3_SCREW2_ELEMENTS, widths=[3.6, 5.4, 2.7, 2.7, 2.6], font_size=8.8)
add_note(doc, 'Type: 1 — с нарезкой, 2 — гладкая секция; Monolit: 1 — монолитный, 0 — рыхлый.')

three_col(doc, 'Таблица 15 — Barrel: корпус (ScenDual3, BarrelDual1)', SCENDUAL3_BARREL)

add_caption(doc, 'Таблица 16 — Barrel sections: тепловые зоны (ScenDual3, BarrelDual1)')
add_table(doc, ['Параметр', 'Описание', 'Зона 1', 'Зона 2'],
          SCENDUAL3_BARREL_SECTIONS, widths=[4.0, 8.0, 2.5, 2.5], font_size=9)
add_note(doc, 'Для двухшнекового варианта температуры зон задаются через параметры теплоносителя.')

three_col(doc, 'Таблица 17 — Die: формующая головка (ScenDual3, DieDual2)', SCENDUAL3_DIE)

add_caption(doc, 'Таблица 18 — Die sections: участки канала головки (ScenDual3, DieDual2)')
add_table(doc, ['Параметр', 'Описание', 'Участок 1', 'Участок 2'],
          SCENDUAL3_DIE_SECTIONS, widths=[4.4, 7.6, 2.5, 2.5], font_size=9)

three_col(doc, 'Таблица 19 — Polymer: полимер (ScenDual3, PolymerDual1)', SCENDUAL3_POLYMER,
          'Значение a приведено в м²/с (1,8E-07).')

three_col(doc, 'Таблица 20 — DOP_DATADual: параметры относительного расхода (ScenDual3)', SCENDUAL3_DOP)
three_col(doc, 'Таблица 21 — FluxDataDual: параметры численного интегрирования (ScenDual3)', SCENDUAL3_FLUX)

# ----------------------------------------------------------------------------
# Заключительная заметка
# ----------------------------------------------------------------------------

p = doc.add_paragraph()
p.paragraph_format.space_before = Pt(12)
r = p.add_run('Что изменялось в эксперименте')
set_run_font(r, size=11, bold=True, color=RGBColor(0x1F, 0x3B, 0x63))

p = doc.add_paragraph()
r = p.add_run(
    'Таблицы 1–21 содержат исходную конфигурацию сценариев. В вычислительном эксперименте '
    'варьировались только частота вращения шнека N (об/мин) и температуры зон корпуса '
    'Tb1, Tb2 (°C). Остальные данные (геометрия шнека, корпуса, головки, свойства полимера) '
    'не изменялись. Значения N, Tb1, Tb2 и соответствующие им G, MVUL, Fs, SSDS по шагам '
    'зафиксированы в журнале приложения и в таблицах 1.2 / 2.2 отчёта report.md.'
)
set_run_font(r, size=10)

add_page_number_footer(doc)

doc.save(OUT)
print('Saved:', OUT)
