import re
import html
import os
import sys

SRC = sys.argv[1] if len(sys.argv) > 1 else r'Docs/Experiment_MVUL/report.md'
DST = os.path.splitext(SRC)[0] + '.html'


def inline(text):
    text = html.escape(text, quote=False)
    text = re.sub(r'\*\*(.+?)\*\*', r'<strong>\1</strong>', text)
    text = re.sub(r'`(.+?)`', r'<code>\1</code>', text)
    return text


def convert(md):
    lines = md.splitlines()
    out = []
    i = 0
    in_list = False

    def close_list():
        nonlocal in_list
        if in_list:
            out.append('</ol>')
            in_list = False

    while i < len(lines):
        line = lines[i]
        stripped = line.strip()

        # Table
        if stripped.startswith('|'):
            close_list()
            rows = []
            while i < len(lines) and lines[i].strip().startswith('|'):
                rows.append(lines[i].strip())
                i += 1
            # rows[1] is separator
            def cells(row):
                return [c.strip() for c in row.strip('|').split('|')]
            header = cells(rows[0])
            body = [cells(r) for r in rows[2:]]
            out.append('<div class="table-wrap"><table>')
            out.append('<thead><tr>' + ''.join(f'<th>{inline(c)}</th>' for c in header) + '</tr></thead>')
            out.append('<tbody>')
            for r in body:
                out.append('<tr>' + ''.join(f'<td>{inline(c)}</td>' for c in r) + '</tr>')
            out.append('</tbody></table></div>')
            continue

        # Image
        m = re.match(r'!\[(.*?)\]\((.*?)\)', stripped)
        if m:
            close_list()
            alt, src = m.group(1), m.group(2)
            out.append(f'<figure><img src="{html.escape(src)}" alt="{html.escape(alt)}">'
                       f'<figcaption>{inline(alt)}</figcaption></figure>')
            i += 1
            continue

        # Headings
        if stripped.startswith('### '):
            close_list()
            out.append(f'<h3>{inline(stripped[4:])}</h3>')
            i += 1
            continue
        if stripped.startswith('## '):
            close_list()
            out.append(f'<h2>{inline(stripped[3:])}</h2>')
            i += 1
            continue
        if stripped.startswith('# '):
            close_list()
            out.append(f'<h1>{inline(stripped[2:])}</h1>')
            i += 1
            continue

        if stripped == '---':
            close_list()
            out.append('<hr>')
            i += 1
            continue

        if stripped.startswith('> '):
            close_list()
            out.append(f'<blockquote>{inline(stripped[2:])}</blockquote>')
            i += 1
            continue

        # Numbered list
        m = re.match(r'\d+\.\s+(.*)', stripped)
        if m:
            if not in_list:
                out.append('<ol>')
                in_list = True
            out.append(f'<li>{inline(m.group(1))}</li>')
            i += 1
            continue

        # Bullet list
        m = re.match(r'-\s+(.*)', stripped)
        if m:
            close_list()
            out.append(f'<ul><li>{inline(m.group(1))}</li></ul>')
            i += 1
            continue

        if stripped == '':
            close_list()
            i += 1
            continue

        close_list()
        # Paragraph: join consecutive non-empty, non-special lines
        para = [stripped]
        i += 1
        while i < len(lines):
            nxt = lines[i].strip()
            if nxt == '' or nxt.startswith('#') or nxt.startswith('|') or nxt.startswith('!') \
                    or nxt == '---' or nxt.startswith('> ') or re.match(r'\d+\.\s+', nxt) \
                    or re.match(r'-\s+', nxt):
                break
            para.append(nxt)
            i += 1
        out.append('<p>' + inline(' '.join(para)) + '</p>')

    close_list()
    return '\n'.join(out)


md = open(SRC, encoding='utf-8').read()
body = convert(md)
_title_match = re.search(r'^#\s+(.*)$', md, re.M)
title = html.escape(_title_match.group(1)) if _title_match else 'Отчёт'

page = f'''<!DOCTYPE html>
<html lang="ru">
<head>
<meta charset="utf-8">
<title>{title}</title>
<style>
  body {{ font-family: "Segoe UI", Arial, sans-serif; line-height: 1.55; max-width: 1180px;
         margin: 24px auto; padding: 0 28px; color: #1d1d1d; background: #fff; }}
  h1 {{ font-size: 28px; border-bottom: 3px solid #3b6ea5; padding-bottom: 8px; }}
  h2 {{ font-size: 22px; margin-top: 34px; border-bottom: 1px solid #c9d6e5; padding-bottom: 4px; }}
  h3 {{ font-size: 18px; margin-top: 24px; }}
  p {{ margin: 10px 0; }}
  code {{ background: #eef2f7; padding: 1px 5px; border-radius: 3px; font-size: 0.95em; }}
  table {{ border-collapse: collapse; width: 100%; margin: 12px 0; font-size: 14px; }}
  th, td {{ border: 1px solid #b9c6d4; padding: 5px 8px; text-align: right; }}
  th {{ background: #e8eef6; }}
  td:first-child, th:first-child {{ text-align: left; }}
  .table-wrap {{ overflow-x: auto; }}
  figure {{ margin: 18px 0; text-align: center; }}
  figure img {{ max-width: 100%; border: 1px solid #c9d6e5; border-radius: 4px; }}
  figcaption {{ font-size: 13px; color: #444; margin-top: 6px; }}
  blockquote {{ margin: 12px 0; padding: 10px 16px; background: #f5f8fc;
                border-left: 4px solid #3b6ea5; }}
  hr {{ border: 0; border-top: 1px solid #c9d6e5; margin: 28px 0; }}
  ul, ol {{ margin: 8px 0 8px 24px; }}
  @media print {{ body {{ max-width: none; margin: 0; }} figure {{ break-inside: avoid; }} }}
</style>
</head>
<body>
{body}
</body>
</html>
'''

open(DST, 'w', encoding='utf-8').write(page)
print(DST, len(page))
