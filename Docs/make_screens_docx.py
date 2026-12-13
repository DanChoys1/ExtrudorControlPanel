# -*- coding: utf-8 -*-
"""Word-документ только со скриншотами: два заголовка и изображения."""

import os
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.section import WD_ORIENT
from docx.oxml.ns import qn

SRC = r'Docs/Experiment_MVUL/docx_screens'
OUT = r'Docs/Experiment_MVUL/screens.docx'

doc = Document()

# A4, узкие поля
section = doc.sections[0]
section.page_width = Cm(21.0)
section.page_height = Cm(29.7)
section.top_margin = Cm(1.5)
section.bottom_margin = Cm(1.5)
section.left_margin = Cm(1.5)
section.right_margin = Cm(1.5)

# Базовый шрифт
normal = doc.styles['Normal']
normal.font.name = 'Times New Roman'
normal.font.size = Pt(12)
normal._element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')

IMAGE_WIDTH = Cm(17.5)


def add_heading_text(text):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(8)
    r = p.add_run(text)
    r.font.name = 'Times New Roman'
    r._element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
    r.font.size = Pt(18)
    r.bold = True
    r.font.color.rgb = RGBColor(0, 0, 0)


def add_image(path):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.add_run().add_picture(path, width=IMAGE_WIDTH)


def add_images(paths):
    for idx, path in enumerate(paths):
        add_image(path)
        if idx % 2 == 1 and idx != len(paths) - 1:
            doc.add_page_break()
        elif idx % 2 == 0:
            # Небольшой вертикальный зазор между двумя изображениями на странице
            gap = doc.add_paragraph()
            gap.paragraph_format.space_before = Pt(0)
            gap.paragraph_format.space_after = Pt(0)
            gap.paragraph_format.line_spacing = Pt(6)

    # Если последняя страница заполнена не полностью, добавляем разрыв
    # только между блоками (его добавит вызывающий код).


single = [os.path.join(SRC, f'single_{i:02d}.png') for i in range(1, 17)]
dual = [os.path.join(SRC, f'dual_{i:02d}.png') for i in range(1, 18)]

add_heading_text('Одношнековый')
add_images(single)

doc.add_page_break()

add_heading_text('Двухшнековый')
add_images(dual)

doc.save(OUT)
print('Saved:', OUT)
