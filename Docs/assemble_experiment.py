from PIL import Image
import os
import shutil
import csv

src = r'Assets/Screenshots'
out = r'Docs/Experiment_MVUL'

for sub in ('scen1', 'scendual3'):
    d = os.path.join(out, sub)
    if os.path.isdir(d):
        shutil.rmtree(d)
    os.makedirs(d, exist_ok=True)


def copy(srcname, dstname, sub, scale=1.0, box=None):
    im = Image.open(os.path.join(src, srcname))
    if box is not None:
        im = im.crop(box)
    if scale != 1.0:
        im = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
    path = os.path.join(out, sub, dstname)
    im.save(path)
    print(path, im.size)


# ---------------- Scen1: single-screw ----------------
copy('ecp_single_scen1_baseline.png', '01_baseline.png', 'scen1')
copy('ecp_single_step1_N16.png', '02_N16.png', 'scen1')
copy('ecp_single_step2_T160_130.png', '03_T160_130.png', 'scen1')
copy('ecp_single_step3_N30_tradeoff.png', '04_N30_tradeoff.png', 'scen1')
copy('ecp_single_step5_N50_SSDS_tradeoff-1.png', '05_N50_tradeoff.png', 'scen1')
copy('ecp_single_final7_full.png', '06_final.png', 'scen1')
copy('ecp_single_final7_log_full.png', '07_log.png', 'scen1')
copy('ecp_single_process.png', '08_process_final.png', 'scen1')
copy('ecp_single_step5_N50_SSDS_tradeoff.png', '09_process_N50.png', 'scen1')

copy('ecp_single_final7_indicators_2x.png', 'zoom_final_indicators.png', 'scen1', box=(0, 400, 1810, 1880))
copy('ecp_single_final7_log_2x.png', 'zoom_log.png', 'scen1', box=(0, 340, 1810, 1140))
copy('ecp_single_process_2x.png', 'zoom_process_final.png', 'scen1', box=(0, 400, 1810, 1660))
copy('ecp_single_step5_N50_SSDS_tradeoff.png', 'zoom_process_N50.png', 'scen1', scale=1.6, box=(0, 170, 910, 945))

# ---------------- ScenDual3: twin-screw ----------------
copy('ecp_dual3_baseline.png', '01_baseline.png', 'scendual3')
copy('ecp_dual3_step1_speed52_T70.png', '02_N5.2_T70.png', 'scendual3')
copy('ecp_dual3_step2_T120_MVUL_out.png', '03_T120_MVUL_out.png', 'scendual3')
copy('ecp_dual3_step3_T60_MVUL_in.png', '04_T60_MVUL_in.png', 'scendual3')
copy('ecp_dual3_log.png', '05_log.png', 'scendual3')
copy('ecp_dual3_process.png', '06_process.png', 'scendual3')

copy('ecp_dual3_step2_T120_MVUL_out.png', 'zoom_T120_MVUL_out.png', 'scendual3', scale=1.6, box=(0, 170, 910, 945))
copy('ecp_dual3_step3_T60_MVUL_in.png', 'zoom_T60_MVUL_in.png', 'scendual3', scale=1.6, box=(0, 170, 910, 945))
copy('ecp_dual3_log.png', 'zoom_log.png', 'scendual3', scale=2.0, box=(0, 185, 910, 410))
copy('ecp_dual3_process.png', 'zoom_process.png', 'scendual3', scale=1.6, box=(0, 170, 910, 945))

# ---------------- CSV ----------------
rows = [
    ['Scen1', 'single', '0:01', 10.00, 190.00, 150.00, '', 24.87, 265.17, 0.00, 1250.65],
    ['Scen1', 'single', '2:00', 16.00, 190.00, 150.00, '', 39.91, 83.76, 0.00, 1247.28],
    ['Scen1', 'single', '4:01', 16.00, 160.00, 130.00, '', 39.26, 54.33, 0.00, 1267.00],
    ['Scen1', 'single', '6:01', 30.00, 160.00, 130.00, '', 71.75, 21.55, 0.13, 1298.38],
    ['Scen1', 'single', '8:01', 16.50, 150.00, 120.00, '', 40.06, 44.45, 0.07, 1279.91],
    ['Scen1', 'single', '10:01', 50.00, 140.00, 110.00, '', 86.87, 12.96, 0.72, 1748.33],
    ['Scen1', 'single', '12:01', 16.50, 150.00, 120.00, '', 40.06, 44.45, 0.07, 1279.91],
    ['ScenDual3', 'dual', '0:00', 10.00, 90.00, 90.00, 0.00, 100.87, 31.24, 1.10, 0.00],
    ['ScenDual3', 'dual', '2:00', 5.20, 70.00, 70.00, 0.00, 50.89, 26.17, 1.13, 0.00],
    ['ScenDual3', 'dual', '4:00', 5.20, 120.00, 120.00, 0.00, 51.75, 136.11, 1.12, 0.00],
    ['ScenDual3', 'dual', '6:00', 5.20, 60.00, 60.00, 0.00, 50.92, 18.90, 1.13, 0.00],
]
csv_path = os.path.join(out, 'experiment_data.csv')
with open(csv_path, 'w', newline='', encoding='utf-8-sig') as f:
    w = csv.writer(f, delimiter=';')
    w.writerow(['Сценарий', 'Модель', 'Время', 'N, об/мин', 'Tb1, °C', 'Tb2, °C', 'Tb3, °C', 'G, кг/ч', 'MVUL, %', 'Fs', 'SSDS'])
    w.writerows(rows)
print(csv_path)
