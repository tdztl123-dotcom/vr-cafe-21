using UnityEngine;

[DisallowMultipleComponent]
public sealed class TuanVendingProduct : MonoBehaviour
{
    [SerializeField] private TuanVendingMachine machine;
    [SerializeField] private GameObject productPrefab;

    public void SelectProduct()
    {
        if (machine) machine.SelectProduct(productPrefab);
    }
}