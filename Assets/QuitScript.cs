using UnityEngine;

public class QuitScript : MonoBehaviour
{
    void Update()
    {
        // Esc теперь открывает панель администратора, поэтому выход —
        // по сочетанию Ctrl+Q (как в большинстве десктопных приложений).
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (ctrl && Input.GetKeyDown(KeyCode.Q))
        {
            Application.Quit();
        }
    }
}
