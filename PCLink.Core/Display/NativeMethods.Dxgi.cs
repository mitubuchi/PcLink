using System;
using System.Runtime.InteropServices;

namespace PCLink.Core.Display
{
    /// <summary>
    /// DXGI Desktop Duplication API の P/Invoke 定義。
    /// COM インターフェースは vtable 順序が正確に一致するよう
    /// すべての継承メソッドをフラットに宣言する。
    /// </summary>
    internal static partial class NativeMethods
    {
        // ── Free functions ─────────────────────────────────────────────────────

        [DllImport("d3d11.dll")]
        internal static extern int D3D11CreateDevice(
            IntPtr            pAdapter,
            int               DriverType,       // D3D_DRIVER_TYPE_HARDWARE = 1
            IntPtr            Software,
            uint              Flags,
            IntPtr            pFeatureLevels,
            uint              FeatureLevels,
            uint              SDKVersion,       // D3D11_SDK_VERSION = 7
            out ID3D11Device  ppDevice,
            IntPtr            pFeatureLevel,
            out ID3D11DeviceContext ppImmediateContext);

        [DllImport("dxgi.dll")]
        internal static extern int CreateDXGIFactory1(
            [In] ref Guid riid,
            out IDXGIFactory1 ppFactory);

        // ── DXGI constants ─────────────────────────────────────────────────────

        internal const int    DXGI_ERROR_WAIT_TIMEOUT    = unchecked((int)0x887A0027);
        internal const int    DXGI_ERROR_ACCESS_LOST     = unchecked((int)0x887A0026);
        internal const uint   DXGI_MAP_READ              = 1;
        internal const int    D3D11_SDK_VERSION          = 7;
        internal const int    D3D_DRIVER_TYPE_HARDWARE   = 1;
        internal const uint   D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x20;
        internal const int    D3D11_USAGE_STAGING        = 3;
        internal const uint   D3D11_CPU_ACCESS_READ      = 0x20000;
        internal const uint   D3D11_BIND_NONE            = 0;
        internal const int    D3D11_MAP_READ             = 1;

        // ── DXGI GUIDs ─────────────────────────────────────────────────────────

        internal static readonly Guid IID_IDXGIFactory1 =
            new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
        internal static readonly Guid IID_IDXGIOutput1 =
            new Guid("00cddea8-939b-4b83-a340-a685226666cc");
        internal static readonly Guid IID_ID3D11Texture2D =
            new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

        // ── Structures ─────────────────────────────────────────────────────────

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_RATIONAL
        {
            public uint Numerator;
            public uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_MODE_DESC
        {
            public uint Width;
            public uint Height;
            public DXGI_RATIONAL RefreshRate;
            public int  Format;           // DXGI_FORMAT
            public int  ScanlineOrdering; // DXGI_MODE_SCANLINE_ORDER
            public int  Scaling;          // DXGI_MODE_SCALING
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_OUTDUPL_DESC
        {
            public DXGI_MODE_DESC ModeDesc;
            public int            Rotation;             // DXGI_MODE_ROTATION
            public int            DesktopImageInSystemMemory; // BOOL
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_OUTDUPL_POINTER_POSITION
        {
            public int  X;
            public int  Y;
            public int  Visible; // BOOL
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_OUTDUPL_FRAME_INFO
        {
            public long LastPresentTime;          // LARGE_INTEGER
            public long LastMouseUpdateTime;      // LARGE_INTEGER
            public uint AccumulatedFrames;
            public int  RectsCoalesced;           // BOOL
            public int  ProtectedContentMaskedOut;// BOOL
            public DXGI_OUTDUPL_POINTER_POSITION PointerPosition;
            public uint TotalMetadataBufferSize;
            public uint PointerShapeBufferSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DXGI_MAPPED_RECT
        {
            public int    Pitch;
            public IntPtr pBits;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT_DXGI
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct D3D11_TEXTURE2D_DESC
        {
            public uint Width;
            public uint Height;
            public uint MipLevels;
            public uint ArraySize;
            public int  Format;      // DXGI_FORMAT
            public uint SampleCount;
            public uint SampleQuality;
            public int  Usage;       // D3D11_USAGE
            public uint BindFlags;
            public uint CPUAccessFlags;
            public uint MiscFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct D3D11_MAPPED_SUBRESOURCE
        {
            public IntPtr pData;
            public uint   RowPitch;
            public uint   DepthPitch;
        }

        // ── COM Interfaces ─────────────────────────────────────────────────────
        // vtable順序: IUnknown の 3 メソッド(QueryInterface/AddRef/Release)は
        // CLR が自動処理するため宣言不要。次が継承チェーンの順で並ぶ。

        // IDXGIObject (aec22fb8-76f3-4639-9be0-28eb43a67a2e)
        // 4 methods after IUnknown
        [ComImport, Guid("aec22fb8-76f3-4639-9be0-28eb43a67a2e"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIObject
        {
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
        }

        // IDXGIAdapter (2411e7e1-12ac-4ccf-bd14-9798e8534dc0)
        // inherits IDXGIObject (4) → flat: 4 + 3 = 7 methods
        [ComImport, Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIAdapter
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIAdapter (3)
            [PreserveSig] int EnumOutputs(uint Output, out IDXGIOutput ppOutput);
            [PreserveSig] int GetDesc(IntPtr pDesc);
            [PreserveSig] int CheckInterfaceSupport(ref Guid InterfaceName, out long pUMDVersion);
        }

        // IDXGIAdapter1 (29038f61-3839-4626-91fd-086879011a05)
        // inherits IDXGIAdapter → flat: 4 + 3 + 1 = 8 methods
        [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIAdapter1
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIAdapter (3)
            [PreserveSig] int EnumOutputs(uint Output, out IDXGIOutput ppOutput);
            [PreserveSig] int GetDesc(IntPtr pDesc);
            [PreserveSig] int CheckInterfaceSupport(ref Guid InterfaceName, out long pUMDVersion);
            // IDXGIAdapter1 (1)
            [PreserveSig] int GetDesc1(IntPtr pDesc);
        }

        // IDXGIFactory (7b7166ec-21c7-44ae-b21a-c9ae321ae369)
        // inherits IDXGIObject (4) → flat: 4 + 5 = 9 methods
        [ComImport, Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIFactory
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIFactory (5)
            [PreserveSig] int EnumAdapters(uint Adapter, out IDXGIAdapter ppAdapter);
            [PreserveSig] int MakeWindowAssociation(IntPtr WindowHandle, uint Flags);
            [PreserveSig] int GetWindowAssociation(out IntPtr pWindowHandle);
            [PreserveSig] int CreateSwapChain(IntPtr pDevice, IntPtr pDesc, out IntPtr ppSwapChain);
            [PreserveSig] int CreateSoftwareAdapter(IntPtr Module, out IntPtr ppAdapter);
        }

        // IDXGIFactory1 (770aae78-f26f-4dba-a829-253c83d1b387)
        // inherits IDXGIFactory → flat: 4 + 5 + 2 = 11 methods
        [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIFactory1
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIFactory (5)
            [PreserveSig] int EnumAdapters(uint Adapter, out IDXGIAdapter ppAdapter);
            [PreserveSig] int MakeWindowAssociation(IntPtr WindowHandle, uint Flags);
            [PreserveSig] int GetWindowAssociation(out IntPtr pWindowHandle);
            [PreserveSig] int CreateSwapChain(IntPtr pDevice, IntPtr pDesc, out IntPtr ppSwapChain);
            [PreserveSig] int CreateSoftwareAdapter(IntPtr Module, out IntPtr ppAdapter);
            // IDXGIFactory1 (2)
            [PreserveSig] int EnumAdapters1(uint Adapter, out IDXGIAdapter1 ppAdapter);
            [PreserveSig] bool IsCurrent();
        }

        // IDXGIOutput (ae02eedb-c735-4690-8d52-5a8dc20213aa)
        // inherits IDXGIObject (4) → flat: 4 + 12 = 16 methods
        [ComImport, Guid("ae02eedb-c735-4690-8d52-5a8dc20213aa"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIOutput
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIOutput (12)
            [PreserveSig] int GetDesc(IntPtr pDesc);
            [PreserveSig] int GetDisplayModeList(int EnumFormat, uint Flags, ref uint pNumModes, IntPtr pDesc);
            [PreserveSig] int FindClosestMatchingMode(IntPtr pModeToMatch, IntPtr pClosestMatch, IntPtr pConcernedDevice);
            [PreserveSig] int WaitForVBlank();
            [PreserveSig] int TakeOwnership(IntPtr pDevice, int Exclusive);
            void ReleaseOwnership();
            [PreserveSig] int GetGammaControlCapabilities(IntPtr pGammaCaps);
            [PreserveSig] int SetGammaControl(IntPtr pArray);
            [PreserveSig] int GetGammaControl(IntPtr pArray);
            [PreserveSig] int SetDisplaySurface(IntPtr pScanoutSurface);
            [PreserveSig] int GetDisplaySurfaceData(IntPtr pDestination);
            [PreserveSig] int GetFrameStatistics(IntPtr pStats);
        }

        // IDXGIOutput1 (00cddea8-939b-4b83-a340-a685226666cc)
        // inherits IDXGIOutput → flat: 4 + 12 + 4 = 20 methods
        [ComImport, Guid("00cddea8-939b-4b83-a340-a685226666cc"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIOutput1
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIOutput (12)
            [PreserveSig] int GetDesc(IntPtr pDesc);
            [PreserveSig] int GetDisplayModeList(int EnumFormat, uint Flags, ref uint pNumModes, IntPtr pDesc);
            [PreserveSig] int FindClosestMatchingMode(IntPtr pModeToMatch, IntPtr pClosestMatch, IntPtr pConcernedDevice);
            [PreserveSig] int WaitForVBlank();
            [PreserveSig] int TakeOwnership(IntPtr pDevice, int Exclusive);
            void ReleaseOwnership();
            [PreserveSig] int GetGammaControlCapabilities(IntPtr pGammaCaps);
            [PreserveSig] int SetGammaControl(IntPtr pArray);
            [PreserveSig] int GetGammaControl(IntPtr pArray);
            [PreserveSig] int SetDisplaySurface(IntPtr pScanoutSurface);
            [PreserveSig] int GetDisplaySurfaceData(IntPtr pDestination);
            [PreserveSig] int GetFrameStatistics(IntPtr pStats);
            // IDXGIOutput1 (4)
            [PreserveSig] int GetDisplayModeList1(int EnumFormat, uint Flags, ref uint pNumModes, IntPtr pDesc);
            [PreserveSig] int FindClosestMatchingMode1(IntPtr pModeToMatch, IntPtr pClosestMatch, IntPtr pConcernedDevice);
            [PreserveSig] int GetDisplaySurfaceData1(IntPtr pDestination);
            [PreserveSig] int DuplicateOutput(
                [MarshalAs(UnmanagedType.IUnknown)] object pDevice,
                out IDXGIOutputDuplication ppOutputDuplication);
        }

        // IDXGIOutputDuplication (191cfac3-a341-470d-b26e-a864f428319c)
        // inherits IDXGIObject (4) → flat: 4 + 8 = 12 methods
        [ComImport, Guid("191cfac3-a341-470d-b26e-a864f428319c"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IDXGIOutputDuplication
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid Name, uint DataSize, IntPtr pData);
            [PreserveSig] int SetPrivateDataInterface(ref Guid Name, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int GetPrivateData(ref Guid Name, ref uint pDataSize, IntPtr pData);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr ppParent);
            // IDXGIOutputDuplication (8)
            void GetDesc(out DXGI_OUTDUPL_DESC pDesc);
            [PreserveSig] int AcquireNextFrame(
                uint TimeoutInMilliseconds,
                out DXGI_OUTDUPL_FRAME_INFO pFrameInfo,
                [MarshalAs(UnmanagedType.IUnknown)] out object ppDesktopResource);
            [PreserveSig] int GetFrameDirtyRects(uint DirtyRectsBufferSize, IntPtr pDirtyRectsBuffer, out uint pDirtyRectsBufferSizeRequired);
            [PreserveSig] int GetFrameMoveRects(uint MoveRectsBufferSize, IntPtr pMoveRectBuffer, out uint pMoveRectsBufferSizeRequired);
            [PreserveSig] int GetFramePointerShape(uint PointerShapeBufferSize, IntPtr pPointerShapeBuffer, out uint pPointerShapeBufferSizeRequired, IntPtr pPointerShapeInfo);
            [PreserveSig] int MapDesktopSurface(out DXGI_MAPPED_RECT pLockedRect);
            [PreserveSig] int UnMapDesktopSurface();
            [PreserveSig] int ReleaseFrame();
        }

        // ID3D11Device (db6f6ddb-ac77-4e88-8253-819df9bbf140)
        // 40+ methods – only minimal subset needed
        [ComImport, Guid("db6f6ddb-ac77-4e88-8253-819df9bbf140"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface ID3D11Device
        {
            [PreserveSig] int CreateBuffer(IntPtr pDesc, IntPtr pInitialData, out IntPtr ppBuffer);
            [PreserveSig] int CreateTexture1D(IntPtr pDesc, IntPtr pInitialData, out IntPtr ppTexture1D);
            [PreserveSig] int CreateTexture2D(
                [In] ref D3D11_TEXTURE2D_DESC pDesc,
                IntPtr pInitialData,
                out IntPtr ppTexture2D);
            // remaining methods abbreviated – not called directly
            [PreserveSig] int CreateTexture3D(IntPtr p, IntPtr q, out IntPtr r);
            [PreserveSig] int CreateShaderResourceView(IntPtr p, IntPtr q, out IntPtr r);
            [PreserveSig] int CreateUnorderedAccessView(IntPtr p, IntPtr q, out IntPtr r);
            [PreserveSig] int CreateRenderTargetView(IntPtr p, IntPtr q, out IntPtr r);
            [PreserveSig] int CreateDepthStencilView(IntPtr p, IntPtr q, out IntPtr r);
            [PreserveSig] int CreateInputLayout(IntPtr p, uint n, IntPtr b, IntPtr s, out IntPtr r);
            [PreserveSig] int CreateVertexShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateGeometryShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateGeometryShaderWithStreamOutput(IntPtr p, IntPtr s, IntPtr q, uint n, IntPtr r2, uint n2, uint s2, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreatePixelShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateHullShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateDomainShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateComputeShader(IntPtr p, IntPtr s, IntPtr cl, out IntPtr r);
            [PreserveSig] int CreateClassLinkage(out IntPtr r);
            [PreserveSig] int CreateBlendState(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateDepthStencilState(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateRasterizerState(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateSamplerState(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateQuery(IntPtr p, out IntPtr r);
            [PreserveSig] int CreatePredicate(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateCounter(IntPtr p, out IntPtr r);
            [PreserveSig] int CreateDeferredContext(uint c, out ID3D11DeviceContext r);
            [PreserveSig] int OpenSharedResource(IntPtr h, ref Guid g, out IntPtr r);
            [PreserveSig] int CheckFormatSupport(int f, out uint r);
            [PreserveSig] int CheckMultisampleQualityLevels(int f, uint c, out uint r);
            void CheckCounterInfo(IntPtr p);
            [PreserveSig] int CheckCounter(IntPtr p, out int t, out uint a, IntPtr n, IntPtr nl, IntPtr u, IntPtr ul, IntPtr d, IntPtr dl);
            [PreserveSig] int CheckFeatureSupport(int f, IntPtr d, uint s);
            [PreserveSig] int GetPrivateData(ref Guid g, ref uint s, IntPtr p);
            [PreserveSig] int SetPrivateData(ref Guid g, uint s, IntPtr p);
            [PreserveSig] int SetPrivateDataInterface(ref Guid g, [MarshalAs(UnmanagedType.IUnknown)] object p);
            int GetFeatureLevel();
            uint GetCreationFlags();
            [PreserveSig] int GetDeviceRemovedReason();
            void GetImmediateContext(out ID3D11DeviceContext ppImmediateContext);
            [PreserveSig] int SetExceptionMode(uint m);
            uint GetExceptionMode();
        }

        // ID3D11DeviceContext – only CopyResource, Map, Unmap are used
        [ComImport, Guid("c0bfa96c-e089-44fb-8eaf-26f8796190da"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface ID3D11DeviceContext
        {
            // ID3D11DeviceChild (2)
            void GetDevice(out IntPtr ppDevice);
            [PreserveSig] int GetPrivateData(ref Guid g, ref uint s, IntPtr p);
            [PreserveSig] int SetPrivateData(ref Guid g, uint s, IntPtr p);
            [PreserveSig] int SetPrivateDataInterface(ref Guid g, [MarshalAs(UnmanagedType.IUnknown)] object p);
            // ID3D11DeviceContext methods – only the ones we need + placeholders
            void VSSetConstantBuffers(uint s, uint n, IntPtr p);
            void PSSetShaderResources(uint s, uint n, IntPtr p);
            void PSSetShader(IntPtr p, IntPtr c, uint n);
            void PSSetSamplers(uint s, uint n, IntPtr p);
            void VSSetShader(IntPtr p, IntPtr c, uint n);
            void DrawIndexed(uint n, uint s, int b);
            void Draw(uint n, uint s);
            [PreserveSig] int Map(IntPtr pResource, uint Subresource, int MapType, uint MapFlags, out D3D11_MAPPED_SUBRESOURCE pMappedResource);
            void Unmap(IntPtr pResource, uint Subresource);
            void PSSetConstantBuffers(uint s, uint n, IntPtr p);
            void IASetInputLayout(IntPtr p);
            void IASetVertexBuffers(uint s, uint n, IntPtr b, IntPtr t, IntPtr o);
            void IASetIndexBuffer(IntPtr b, int f, uint o);
            void DrawIndexedInstanced(uint a, uint b, uint c, int d, uint e);
            void DrawInstanced(uint a, uint b, uint c, uint d);
            void GSSetConstantBuffers(uint s, uint n, IntPtr p);
            void GSSetShader(IntPtr p, IntPtr c, uint n);
            void IASetPrimitiveTopology(int t);
            void VSSetShaderResources(uint s, uint n, IntPtr p);
            void VSSetSamplers(uint s, uint n, IntPtr p);
            void Begin(IntPtr p);
            void End(IntPtr p);
            [PreserveSig] int GetData(IntPtr p, IntPtr pD, uint s, uint f);
            void SetPredication(IntPtr p, int v);
            void GSSetShaderResources(uint s, uint n, IntPtr p);
            void GSSetSamplers(uint s, uint n, IntPtr p);
            void OMSetRenderTargets(uint n, IntPtr p, IntPtr d);
            void OMSetRenderTargetsAndUnorderedAccessViews(uint n, IntPtr p, IntPtr d, uint u, uint un, IntPtr ua, IntPtr ic);
            void OMSetBlendState(IntPtr b, float[] bF, uint m);
            void OMSetDepthStencilState(IntPtr d, uint r);
            void SOSetTargets(uint n, IntPtr b, IntPtr o);
            void DrawAuto();
            void DrawIndexedInstancedIndirect(IntPtr b, uint o);
            void DrawInstancedIndirect(IntPtr b, uint o);
            void Dispatch(uint x, uint y, uint z);
            void DispatchIndirect(IntPtr b, uint o);
            void RSSetState(IntPtr r);
            void RSSetViewports(uint n, IntPtr v);
            void RSSetScissorRects(uint n, IntPtr r);
            void CopySubresourceRegion(IntPtr d, uint ds, uint dx, uint dy, uint dz, IntPtr s, uint ss, IntPtr sr);
            void CopyResource(IntPtr pDstResource, IntPtr pSrcResource);
            // ... remaining methods omitted (not called)
        }
    }
}
