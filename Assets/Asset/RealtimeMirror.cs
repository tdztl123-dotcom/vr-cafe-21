using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(Renderer))]
public sealed class RealtimeMirror : MonoBehaviour
{
    public Camera playerCamera;

    [Tooltip("1 = bình thường. Tăng để lấy góc rộng hơn.")]
    [Range(1f, 2f)]
    public float wideView = 1f;

    [Tooltip("Với mặt kính Plane hiện tại: X = 0, Y = 1, Z = 0.")]
    public Vector3 localNormal = Vector3.up;

    public LayerMask reflectionLayers = ~0;

    [Range(256, 2048)]
    public int textureWidth = 1024;

    [Range(0.001f, 0.1f)]
    public float clipOffset = 0.02f;

    [Tooltip("Bật nếu hình phản chiếu bị lộn trên dưới.")]
    public bool flipY;

    Camera mirrorCamera;
    RenderTexture reflection;
    Renderer surface;
    MaterialPropertyBlock properties;

    bool previousInvert;
    bool changedCulling;

    void OnEnable()
    {
        surface = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();

        if (!playerCamera)
            playerCamera = Camera.main;

        GameObject cameraObject =
            new GameObject(name + " Reflection Camera");

        cameraObject.hideFlags = HideFlags.HideAndDontSave;

        mirrorCamera = cameraObject.AddComponent<Camera>();
        mirrorCamera.enabled = false;

        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
    }

    void LateUpdate()
    {
        if (!playerCamera)
            playerCamera = Camera.main;

        if (!playerCamera || !surface.enabled)
        {
            mirrorCamera.enabled = false;
            return;
        }

        Vector3 normal =
            transform.TransformDirection(localNormal).normalized;

        if (normal.sqrMagnitude < 0.5f)
        {
            mirrorCamera.enabled = false;
            return;
        }

        Vector3 point = transform.position;

        if (Vector3.Dot(
                normal,
                playerCamera.transform.position - point) < 0f)
        {
            normal = -normal;
        }

        int width = Mathf.Clamp(textureWidth, 256, 2048);

        int height = Mathf.Max(
            128,
            Mathf.RoundToInt(
                width / Mathf.Max(0.1f, playerCamera.aspect)));

        if (!reflection ||
            reflection.width != width ||
            reflection.height != height)
        {
            ReleaseTexture();

            reflection = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32);

            reflection.name = name + " Live Reflection";
            reflection.antiAliasing = 1;
            reflection.Create();
        }

        // Sao chép thiết lập camera người chơi.
        mirrorCamera.CopyFrom(playerCamera);
        mirrorCamera.tag = "Untagged";
        mirrorCamera.targetTexture = reflection;
        mirrorCamera.rect = new Rect(0f, 0f, 1f, 1f);
        mirrorCamera.aspect = playerCamera.aspect;
        mirrorCamera.depth = playerCamera.depth - 10f;
        mirrorCamera.allowMSAA = false;
        mirrorCamera.allowHDR = false;
        mirrorCamera.useOcclusionCulling = false;

        // Bỏ qua layer của mặt gương để tránh tự chụp chính nó.
        mirrorCamera.cullingMask =
            reflectionLayers.value & ~(1 << gameObject.layer);

        UniversalAdditionalCameraData data =
            mirrorCamera.GetUniversalAdditionalCameraData();

        data.renderType = CameraRenderType.Base;
        data.renderPostProcessing = false;
        data.allowXRRendering = false;
        data.requiresColorTexture = false;
        data.requiresDepthTexture = false;

        // Tạo phép phản chiếu qua mặt gương.
        float distance = -Vector3.Dot(normal, point);

        Vector4 plane = new Vector4(
            normal.x,
            normal.y,
            normal.z,
            distance);

        Matrix4x4 reflect = ReflectionMatrix(plane);

        Vector3 reflectedPosition =
            reflect.MultiplyPoint(playerCamera.transform.position);

        Vector3 reflectedForward =
            reflect.MultiplyVector(playerCamera.transform.forward);

        Vector3 reflectedUp =
            reflect.MultiplyVector(playerCamera.transform.up);

        mirrorCamera.transform.SetPositionAndRotation(
            reflectedPosition,
            Quaternion.LookRotation(reflectedForward, reflectedUp));

        mirrorCamera.worldToCameraMatrix =
            playerCamera.worldToCameraMatrix * reflect;

        // Mặt phẳng cắt: loại phần phía sau mặt gương.
        Vector3 cameraPoint =
            mirrorCamera.worldToCameraMatrix.MultiplyPoint(
                point + normal * clipOffset);

        Vector3 cameraNormal =
            mirrorCamera.worldToCameraMatrix
                .MultiplyVector(normal)
                .normalized;

        Vector4 clipPlane = new Vector4(
            cameraNormal.x,
            cameraNormal.y,
            cameraNormal.z,
            -Vector3.Dot(cameraPoint, cameraNormal));

        // Điều chỉnh độ rộng hình phản chiếu.
        Matrix4x4 projection = playerCamera.projectionMatrix;

        float zoom = Mathf.Clamp(wideView, 1f, 2f);

        projection.m00 /= zoom;
        projection.m11 /= zoom;

        mirrorCamera.projectionMatrix = projection;

        mirrorCamera.projectionMatrix =
            mirrorCamera.CalculateObliqueMatrix(clipPlane);

        // Đưa hình phản chiếu vào shader của mặt kính.
        surface.GetPropertyBlock(properties);

        properties.SetTexture("_ReflectionTex", reflection);
        properties.SetFloat("_FlipY", flipY ? 1f : 0f);

        surface.SetPropertyBlock(properties);

        mirrorCamera.enabled = true;
    }

    static Matrix4x4 ReflectionMatrix(Vector4 plane)
    {
        Matrix4x4 matrix = Matrix4x4.identity;

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                matrix[row, column] -=
                    2f * plane[row] * plane[column];
            }

            matrix[row, 3] = -2f * plane.w * plane[row];
        }

        return matrix;
    }

    void BeginCamera(
        ScriptableRenderContext context,
        Camera camera)
    {
        if (camera != mirrorCamera)
            return;

        previousInvert = GL.invertCulling;
        GL.invertCulling = !previousInvert;
        changedCulling = true;
    }

    void EndCamera(
        ScriptableRenderContext context,
        Camera camera)
    {
        if (camera != mirrorCamera || !changedCulling)
            return;

        GL.invertCulling = previousInvert;
        changedCulling = false;
    }

    void ReleaseTexture()
    {
        if (!reflection)
            return;

        if (mirrorCamera)
            mirrorCamera.targetTexture = null;

        reflection.Release();
        Destroy(reflection);
        reflection = null;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;

        if (changedCulling)
            GL.invertCulling = previousInvert;

        changedCulling = false;

        if (mirrorCamera)
            mirrorCamera.enabled = false;

        ReleaseTexture();

        /*if (surface && properties != null)
        {
            surface.GetPropertyBlock(properties);
            properties.SetTexture("_ReflectionTex", null);
            surface.SetPropertyBlock(properties);
        }*/
        if (surface && properties != null)
        {
            surface.GetPropertyBlock(properties);
            properties.SetTexture("_ReflectionTex", Texture2D.blackTexture);
            surface.SetPropertyBlock(properties);
        }

        if (mirrorCamera)
            Destroy(mirrorCamera.gameObject);
    }
}