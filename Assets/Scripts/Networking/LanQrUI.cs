using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using EachOneCoin.Networking;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

public sealed class LanQrUI : MonoBehaviour
{
    [SerializeField] private RawImage image;
    [SerializeField] private TMP_Text message;
    [SerializeField] private Button scanButton;
    [SerializeField] private Button addressButton;
    [SerializeField] private Button cameraButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private RawImage scanPreviewImage;
    [SerializeField] private TMP_Text scanMessageText;
    private LanNetworkManager network;
    private readonly List<IPAddress> addresses = new List<IPAddress>();
    private WebCamTexture cameraTexture;
    private Texture2D qrTexture;
    private Coroutine scanner;
    private int addressIndex;
    private int cameraIndex;
    private bool displayingHost;
    private bool selectedCamera;
    private bool scanning;
    private bool requestingPermission;
    private readonly BarcodeReaderGeneric reader = new BarcodeReaderGeneric { AutoRotate = true, Options = new DecodingOptions { PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }, TryHarder = true } };

    public bool IsScanning => scanning || requestingPermission;
    public string LastScanError { get; private set; } = string.Empty;
    public event Action<string> ScanError;
    public string CurrentHostAddressText => message != null ? message.text : string.Empty;

    public void Initialize(LanNetworkManager manager) { network = manager; }

    public void BindPaperViews(RawImage scanPreview, TMP_Text scanMsg)
    {
        if (scanPreview != null) scanPreviewImage = scanPreview;
        if (scanMsg != null) scanMessageText = scanMsg;
    }

    private RawImage ActiveScanImage => scanPreviewImage != null ? scanPreviewImage : image;

    private void SetHostMessage(string text)
    {
        if (message != null) message.text = text ?? string.Empty;
    }

    private void SetScanMessage(string text)
    {
        TMP_Text target = scanMessageText != null ? scanMessageText : message;
        if (target != null) target.text = text ?? string.Empty;
    }

    private void ReportScanError(string text)
    {
        LastScanError = text ?? string.Empty;
        SetScanMessage(LastScanError);
        if (!string.IsNullOrEmpty(LastScanError)) ScanError?.Invoke(LastScanError);
    }

    private void OnEnable() { RefreshState(); }
    private void OnDisable() { StopScan(); ClearQr(); displayingHost = false; }
    private void Update() { RefreshState(); }
    private void RefreshState()
    {
        if (network == null) return;
        bool hosting = NetworkServer.active && network.HasSnapshot;
        bool idle = !NetworkClient.active && !NetworkServer.active;
        bool joinedClient = !NetworkServer.active && NetworkClient.isConnected && network.HasSnapshot;
        ApplyState(hosting, idle, joinedClient);
    }
    private void ApplyState(bool hosting, bool idle, bool joinedClient)
    {
        if (joinedClient)
        {
            if (IsScanning || scanner != null || cameraTexture != null) StopScan();
            if (qrTexture != null || (image != null && image.gameObject.activeSelf)) ClearQr();
            if (message != null && message.text.Length != 0) message.text = string.Empty;
        }
        if (hosting && !displayingHost) { displayingHost = true; RefreshAddresses(); }
        if (!hosting && displayingHost) { displayingHost = false; ClearQr(); SetHostMessage(string.Empty); }
        bool scanActive = IsScanning;
        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(idle && !scanActive);
            scanButton.interactable = idle && !scanActive;
        }
        if (addressButton != null)
        {
            addressButton.gameObject.SetActive(hosting);
            addressButton.interactable = hosting && (network == null || !network.MatchStarted);
        }
        if (cameraButton != null) cameraButton.gameObject.SetActive(scanActive && WebCamTexture.devices.Length > 1);
        if (cancelButton != null) cancelButton.gameObject.SetActive(scanActive);
    }
    public void NextAddress() { if (addresses.Count == 0) { RefreshAddresses(); return; } addressIndex = (addressIndex + 1) % addresses.Count; ShowQr(); }
    private void RefreshAddresses()
    {
        addresses.Clear(); addressIndex = 0;
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                if (nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    foreach (var item in nic.GetIPProperties().UnicastAddresses)
                    {
                        var ip = item.Address;
                        if (ip.AddressFamily == AddressFamily.InterNetwork && !addresses.Contains(ip))
                            try { LanInvitation.Encode(ip, 1); addresses.Add(ip); } catch (ArgumentException) { }
                    }
        }
        catch (Exception e) { Debug.LogWarning("无法枚举网络地址：" + e.GetType().Name); }
        addresses.Sort((a, b) => AddressRank(a).CompareTo(AddressRank(b)));
        ShowQr();
    }
    private static int AddressRank(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return bytes[0] == 10 || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) || (bytes[0] == 192 && bytes[1] == 168) ? 0 : 1;
    }
    private void ShowQr()
    {
        ClearQr();
        if (addresses.Count == 0) { SetHostMessage("未找到可用 IPv4 地址"); return; }
        var kcp = network.transport as kcp2k.KcpTransport;
        if (kcp == null || kcp.port == 0) { SetHostMessage("无法获取房间端口"); return; }
        string payload = LanInvitation.Encode(addresses[addressIndex], kcp.port);
        qrTexture = LanQrCodeTextureBuilder.BuildFourColorQrTexture(payload);
        if (image != null)
        {
            image.texture = qrTexture;
            image.gameObject.SetActive(true);
        }
        string addrText = addresses[addressIndex] + ":" + kcp.port;
        if (addresses.Count > 1) addrText += " (" + (addressIndex + 1) + "/" + addresses.Count + ")";
        SetHostMessage(addrText);
    }
    private void ClearQr() { if (qrTexture != null) Destroy(qrTexture); qrTexture = null; if (image != null) { image.texture = null; image.gameObject.SetActive(false); } }
    public void BeginScan()
    {
        if (IsScanning || NetworkClient.active || NetworkServer.active) return;
        LastScanError = string.Empty;
        scanning = true;
        scanner = StartCoroutine(Scan());
        if (!scanning) scanner = null;
    }
    public void CancelScan() { StopScan(); SetScanMessage("已取消扫码"); }
    public void NextCamera()
    {
        if (NetworkClient.active || NetworkServer.active) return;
        cameraIndex++;
        selectedCamera = true;
        StopScan();
        LastScanError = string.Empty;
        scanning = true;
        scanner = StartCoroutine(Scan());
        if (!scanning) scanner = null;
    }
    private IEnumerator Scan()
    {
        SetScanMessage("正在请求摄像头权限…");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
        {
            bool completed = false;
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionGranted += _ => completed = true;
            callbacks.PermissionDenied += _ => completed = true;
            callbacks.PermissionDeniedAndDontAskAgain += _ => completed = true;
            requestingPermission = true;
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, callbacks);
            while (!completed) yield return null;
            requestingPermission = false;
        }
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera)) { scanning = false; scanner = null; ReportScanError("摄像头权限被拒绝，请在系统设置中允许"); yield break; }
#elif UNITY_IOS || UNITY_WEBGL
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam)) { scanning = false; scanner = null; ReportScanError("摄像头权限被拒绝，请在系统设置中允许"); yield break; }
#else
        yield return null;
#endif
        var devices = WebCamTexture.devices;
        if (devices.Length == 0) { scanning = false; scanner = null; ReportScanError("未找到摄像头"); yield break; }
        if (!selectedCamera) { for (int i = 0; i < devices.Length; i++) if (!devices[i].isFrontFacing) { cameraIndex = i; break; } selectedCamera = true; }
        cameraIndex %= devices.Length;
        cameraTexture = new WebCamTexture(devices[cameraIndex].name, 640, 480, 15);
        RawImage preview = ActiveScanImage;
        if (preview != null)
        {
            preview.texture = cameraTexture;
            preview.gameObject.SetActive(true);
        }
        cameraTexture.Play();
        SetScanMessage("请将二维码对准摄像头");
        float deadline = Time.realtimeSinceStartup + 10f;
        while (!cameraTexture.didUpdateThisFrame && Time.realtimeSinceStartup < deadline) yield return null;
        if (!cameraTexture.didUpdateThisFrame) { StopScan(); ReportScanError("摄像头启动失败"); yield break; }
        while (cameraTexture != null)
        {
            if (cameraTexture.didUpdateThisFrame && cameraTexture.width > 16 && cameraTexture.height > 16)
            {
                if (preview != null)
                {
                    preview.rectTransform.localEulerAngles = new Vector3(0, 0, -cameraTexture.videoRotationAngle);
                    preview.rectTransform.localScale = new Vector3(1, cameraTexture.videoVerticallyMirrored ? -1 : 1, 1);
                }
                var pixels = cameraTexture.GetPixels32();
                var bytes = new byte[pixels.Length * 4];
                for (int i = 0; i < pixels.Length; i++) { int n = i * 4; bytes[n] = pixels[i].r; bytes[n + 1] = pixels[i].g; bytes[n + 2] = pixels[i].b; bytes[n + 3] = pixels[i].a; }
                var result = reader.Decode(new RGBLuminanceSource(bytes, cameraTexture.width, cameraTexture.height, RGBLuminanceSource.BitmapFormat.RGBA32));
                if (result != null)
                {
                    if (LanInvitation.TryDecode(result.Text, out var ip, out var port)) { StopScan(); SetScanMessage("已识别，正在连接…"); network.JoinRoom(ip.ToString(), port); yield break; }
                    SetScanMessage("二维码不是有效的房间邀请");
                }
            }
            yield return new WaitForSecondsRealtime(.3f);
        }
        scanning = false;
        scanner = null;
    }
    private void OnApplicationPause(bool paused) { if (paused && scanning && !requestingPermission) { StopScan(); ReportScanError("扫码已暂停，请重新打开"); } }
    private void StopScan()
    {
        scanning = false;
        requestingPermission = false;
        if (scanner != null) { StopCoroutine(scanner); scanner = null; }
        if (cameraTexture != null) { cameraTexture.Stop(); Destroy(cameraTexture); cameraTexture = null; }
        if (scanPreviewImage != null)
        {
            scanPreviewImage.rectTransform.localEulerAngles = Vector3.zero;
            scanPreviewImage.rectTransform.localScale = Vector3.one;
            scanPreviewImage.texture = null;
            scanPreviewImage.gameObject.SetActive(false);
        }
        if (image != null && scanPreviewImage == null)
        {
            image.rectTransform.localEulerAngles = Vector3.zero;
            image.rectTransform.localScale = Vector3.one;
            if (qrTexture == null)
            {
                image.texture = null;
                image.gameObject.SetActive(false);
            }
        }
    }
}
