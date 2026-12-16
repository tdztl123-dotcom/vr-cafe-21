using UnityEngine;

[DisallowMultipleComponent]
public sealed class TuanVendingMachine : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    private GameObject selectedProduct;
    private bool dispensing;
    private float readyAt;

    public void SelectProduct(GameObject product)
    {
        if (product && !dispensing)
            selectedProduct = product;
    }

    public void Confirm()
    {
        if (!selectedProduct || !spawnPoint || dispensing) return;

        // Lock before instantiation so callbacks cannot dispense twice.
        dispensing = true;
        readyAt = Time.unscaledTime + 0.35f;
        Instantiate(selectedProduct, spawnPoint.position, spawnPoint.rotation);
        selectedProduct = null;
    }

    private void Update()
    {
        if (dispensing && Time.unscaledTime >= readyAt) dispensing = false;
    }

    private void OnDisable()
    {
        selectedProduct = null;
        dispensing = false;
    }
}