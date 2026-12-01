
using UnityEngine;
using UnityEngine.UI;

public class EnemyHPBar : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Slider hpSlider;

    [Header("表示設定")]
    [SerializeField] private bool hideWhenFull = true;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
            return;

        // カメラと同じ向きにする
        transform.rotation =
            mainCamera.transform.rotation;
    }

    public void SetHP(int currentHP, int maxHP)
    {
        hpSlider.maxValue = maxHP;
        hpSlider.value = currentHP;

        bool visible =
            currentHP > 0 &&
            (!hideWhenFull || currentHP < maxHP);

        hpSlider.gameObject.SetActive(visible);
    }
}
