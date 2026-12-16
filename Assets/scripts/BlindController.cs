using UnityEngine;

public class BlindController : MonoBehaviour
{
    public enum Axis
    {
        X,
        Y,
        Z
    }

    [Header("Các object của rèm")]
    public Transform curtainFabric;
    public Transform bottomBar;

    [Header("Trục dọc")]
    public Axis curtainHeightAxis = Axis.Z;
    public Axis parentVerticalAxis = Axis.Z;
    public bool verticalAxisIsNegative = false;

    [Header("Tốc độ và giới hạn")]
    public float speed = 0.5f;

    [Range(0.01f, 0.2f)]
    public float remainingFabric = 0.05f;

    private Vector3 startScale;
    private Vector3 startPosition;
    private Vector3 topPointOnMesh;
    private Vector3 fixedTopPoint;
    private Vector3 barStartPosition;

    private float fabricHeight;
    private float openAmount;
    private int direction;
    private int heightAxisIndex;
    private float axisSign;

    private bool isReady;

    void Awake()
    {
        if (curtainFabric == null)
        {
            Debug.LogError("BlindController: Chưa gán Tam vai rem vào Curtain Fabric.");
            enabled = false;
            return;
        }

        MeshFilter meshFilter = curtainFabric.GetComponentInChildren<MeshFilter>();

        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("BlindController: Không tìm thấy MeshFilter trên Tam vai rem.");
            enabled = false;
            return;
        }

        // Dùng đúng Transform đang chứa mesh, kể cả khi MeshFilter nằm ở object con.
        curtainFabric = meshFilter.transform;

        Bounds bounds = meshFilter.sharedMesh.bounds;

        heightAxisIndex = GetAxisIndex(curtainHeightAxis);
        axisSign = verticalAxisIsNegative ? -1f : 1f;

        startScale = curtainFabric.localScale;
        startPosition = curtainFabric.localPosition;

        // Chọn mép trên của mesh theo trục dọc đã đặt trong Inspector.
        topPointOnMesh = bounds.center;
        topPointOnMesh[heightAxisIndex] =
            axisSign > 0f
                ? bounds.max[heightAxisIndex]
                : bounds.min[heightAxisIndex];

        // Ghi lại vị trí mép trên để giữ mép đó cố định khi vải thu ngắn.
        fixedTopPoint = startPosition +
            curtainFabric.localRotation *
            Vector3.Scale(topPointOnMesh, startScale);

        fabricHeight =
            bounds.size[heightAxisIndex] *
            Mathf.Abs(startScale[heightAxisIndex]);

        if (bottomBar != null)
            barStartPosition = bottomBar.localPosition;

        isReady = true;
        ApplyCurtainPosition();
    }

    void Update()
    {
        if (!isReady)
            return;

        openAmount = Mathf.Clamp01(
            openAmount + direction * Mathf.Max(0f, speed) * Time.deltaTime
        );

        ApplyCurtainPosition();
    }

    private void ApplyCurtainPosition()
    {
        float heightScale = Mathf.Lerp(1f, remainingFabric, openAmount);

        Vector3 newScale = startScale;
        newScale[heightAxisIndex] =
            startScale[heightAxisIndex] * heightScale;

        curtainFabric.localScale = newScale;

        curtainFabric.localPosition = fixedTopPoint -
            curtainFabric.localRotation *
            Vector3.Scale(topPointOnMesh, newScale);

        if (bottomBar != null)
        {
            Vector3 movementAxis = GetAxisVector(parentVerticalAxis) * axisSign;

            bottomBar.localPosition = barStartPosition +
                movementAxis * fabricHeight * openAmount;
        }
    }

    private int GetAxisIndex(Axis axis)
    {
        switch (axis)
        {
            case Axis.X: return 0;
            case Axis.Y: return 1;
            default: return 2;
        }
    }

    private Vector3 GetAxisVector(Axis axis)
    {
        switch (axis)
        {
            case Axis.X: return Vector3.right;
            case Axis.Y: return Vector3.up;
            default: return Vector3.forward;
        }
    }

    // Nối vào Select Entered của nút Lên.
    public void StartOpening()
    {
        direction = 1;
    }

    // Nối vào Select Entered của nút Xuống.
    public void StartClosing()
    {
        direction = -1;
    }

    // Nối vào Select Exited của cả hai nút.
    public void StopMotion()
    {
        direction = 0;
    }
}