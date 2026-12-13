import os
import shutil

src = r'Assets/Screenshots/ForDocx'
dst = r'Docs/Experiment_MVUL/docx_screens'
if os.path.isdir(dst):
    shutil.rmtree(dst)
os.makedirs(dst, exist_ok=True)

# Подготовка двух переименованных/заменённых файлов
shutil.copyfile(os.path.join(src, 'state_check2.png'),
                os.path.join(src, 'scen1_input_04_die_section2.png'))
shutil.copyfile(os.path.join(src, 'scen1_input_10_film_top_retry.png'),
                os.path.join(src, 'scen1_input_12_model.png'))

single = [
    'scen1_input_01_extruder_top_zone1.png',
    'scen1_input_02_extruder_top_zone2.png',
    'scen1_input_03_die_section1_scroll.png',
    'scen1_input_04_die_section2.png',
    'scen1_input_05_die_section3.png',
    'scen1_input_06_die_section4.png',
    'scen1_input_07_screw_data.png',
    'scen1_input_08_screw_element1.png',
    'scen1_input_09_screw_element2.png',
    'scen1_input_11_film_tab.png',
    'scen1_input_12_model.png',
    'scen1_result_protocol.png',
    'scen1_result_trends.png',
    'scen1_result_process.png',
    'scen1_result_color.png',
    'scen1_control_panel.png',
]

dual = [
    'scendual3_input_01_top_barrel1.png',
    'scendual3_input_02_top_barrel2.png',
    'scendual3_input_03_die1.png',
    'scendual3_input_04_die2.png',
    'scendual3_input_05_screw1_data.png',
    'scendual3_input_06_screw1_e2.png',
    'scendual3_input_07_screw1_e3.png',
    'scendual3_input_08_screw2_data_e1.png',
    'scendual3_input_09_screw2_e2.png',
    'scendual3_input_10_screw2_e3.png',
    'scendual3_input_11_film_top.png',
    'scendual3_input_12_model.png',
    'scendual3_result_protocol.png',
    'scendual3_result_trends.png',
    'scendual3_result_process.png',
    'scendual3_result_color.png',
    'scendual3_control_panel.png',
]

for i, name in enumerate(single, 1):
    shutil.copyfile(os.path.join(src, name), os.path.join(dst, f'single_{i:02d}.png'))
for i, name in enumerate(dual, 1):
    shutil.copyfile(os.path.join(src, name), os.path.join(dst, f'dual_{i:02d}.png'))

print('single:', len(single), 'dual:', len(dual))
