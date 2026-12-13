from PIL import Image
import os

src = r'Assets/Screenshots'
out = r'Docs/Experiment_MVUL'
os.makedirs(os.path.join(out, 'scen1'), exist_ok=True)
os.makedirs(os.path.join(out, 'scendual3'), exist_ok=True)


def copy(srcname, dstname):
    im = Image.open(os.path.join(src, srcname))
    dst = os.path.join(out, dstname)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    im.save(dst)
    print(dst, im.size)


def crop(srcname, box, dstname, scale=1.0):
    im = Image.open(os.path.join(src, srcname))
    c = im.crop(box)
    if scale != 1.0:
        c = c.resize((int(c.width * scale), int(c.height * scale)), Image.LANCZOS)
    path = os.path.join(out, dstname)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    c.save(path)
    print(path, c.size)


# --- Single-screw (Scen1) ---
copy('ecp_single_scen1_baseline.png', 'scen1/01_baseline_full.png')
copy('ecp_single_step1_N16.png', 'scen1/02_speed16_full.png')
copy('ecp_single_step2_T160_130.png', 'scen1/03_temp160_130_full.png')
copy('ecp_single_step3_N30_tradeoff.png', 'scen1/04_speed30_full.png')
copy('ecp_single_step4_final_compromise.png', 'scen1/05_final_full.png')
copy('ecp_single_log.png', 'scen1/06_log_full.png')
copy('ecp_single_process.png', 'scen1/07_process_full.png')

crop('ecp_single_final_indicators_2x.png', (0, 400, 1810, 1880), 'scen1/05_final_indicators_zoom.png')
crop('ecp_single_log_2x.png', (0, 340, 1810, 900), 'scen1/06_log_zoom.png')
crop('ecp_single_process_2x.png', (0, 400, 1810, 1660), 'scen1/07_process_zoom.png')

# --- Twin-screw (ScenDual3) ---
copy('ecp_dual3_baseline.png', 'scendual3/01_baseline_full.png')
copy('ecp_dual3_step1_speed52_T70.png', 'scendual3/02_speed52_T70_full.png')
copy('ecp_dual3_step2_T120_MVUL_out.png', 'scendual3/03_T120_MVUL_out_full.png')
copy('ecp_dual3_step3_T60_MVUL_in.png', 'scendual3/04_T60_MVUL_in_full.png')
copy('ecp_dual3_log.png', 'scendual3/05_log_full.png')
copy('ecp_dual3_process.png', 'scendual3/06_process_full.png')

crop('ecp_dual3_step3_T60_MVUL_in.png', (0, 170, 910, 945), 'scendual3/04_T60_MVUL_in_zoom.png', 1.6)
crop('ecp_dual3_step2_T120_MVUL_out.png', (0, 170, 910, 945), 'scendual3/03_T120_MVUL_out_zoom.png', 1.6)
crop('ecp_dual3_log.png', (0, 185, 910, 410), 'scendual3/05_log_zoom.png', 2.0)
crop('ecp_dual3_process.png', (0, 170, 910, 945), 'scendual3/06_process_zoom.png', 1.6)
