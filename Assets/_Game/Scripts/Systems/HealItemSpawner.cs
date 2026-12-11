
using UnityEngine;

public class HealItemSpawner : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private HealItem healItemPrefab;
    [SerializeField] private Transform itemParent;

    [Header("出現位置")]
    [SerializeField] private float groundHeight = 0.3f;

    public void TrySpawn(
        Vector3 position,
        float dropRate
    )
    {
        if (healItemPrefab == null)
            return;

        dropRate = Mathf.Clamp01(dropRate);

        if (dropRate <= 0f)
            return;

        if (dropRate < 1f &&
            Random.value >= dropRate)
            return;

        position.y = groundHeight;

        Instantiate(
            healItemPrefab,
            position,
            Quaternion.identity,
            itemParent
        );
    }
}
