using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using KutiDock.Core;
using KutiDock.Mac.Interop;
using Vortice.D3DCompiler;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectComposition;
using Vortice.Mathematics;

namespace KutiDock.Mac.Core;

internal sealed class GenieRenderer
{
	private const string Shaders = "Texture2D tex : register(t0);\nSamplerState smp : register(s0);\nstruct VSIn { float2 pos : POSITION; float2 uv : TEXCOORD0; };\nstruct PSIn { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };\nPSIn VS(VSIn i) { PSIn o; o.pos = float4(i.pos, 0, 1); o.uv = i.uv; return o; }\nfloat4 PS(PSIn i) : SV_TARGET { return tex.Sample(smp, i.uv); }";

	private readonly BlockingCollection<GenieJob> _jobs = new BlockingCollection<GenieJob>();

	private readonly Thread _thread;

	private ID3D11Device? _device;

	private ID3D11DeviceContext? _context;

	private IDXGIFactory2? _factory;

	private IDCompositionDevice? _dcomp;

	private ID3D11VertexShader? _vs;

	private ID3D11PixelShader? _ps;

	private ID3D11InputLayout? _layout;

	private ID3D11SamplerState? _sampler;

	private ID3D11Buffer? _vertexBuffer;

	private readonly GenieMesh.Vertex[] _vertices = new GenieMesh.Vertex[512];

	public static Action? DeviceLost;

	public static GenieRenderer Instance { get; } = new GenieRenderer();

	public bool Available { get; private set; } = true;

	private GenieRenderer()
	{
		_thread = new Thread(Run)
		{
			IsBackground = true,
			Name = "Kuti Dock genie",
			Priority = ThreadPriority.AboveNormal
		};
		_thread.Start();
	}

	public void Enqueue(GenieJob job)
	{
		_jobs.Add(job);
	}

	private void Run()
	{
		foreach (GenieJob item in _jobs.GetConsumingEnumerable())
		{
			try
			{
				if ((object)_device == null && !Initialize())
				{
					Available = false;
					item.Post(item.Started);
					item.Post(item.Finished);
					item.Post(item.Ended);
				}
				else
				{
					Play(item);
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Genie effect");
				ReleaseDevice();
				if (RenderRestartPolicy.IsRenderFailure(ex))
				{
					NotifyDeviceLost();
				}
				item.Post(item.Started);
				item.Post(item.Finished);
				item.Post(item.Ended);
			}
		}
	}

	private bool Initialize()
	{
		try
		{
			FeatureLevel[] featureLevels = new FeatureLevel[3]
			{
				FeatureLevel.Level_11_0,
				FeatureLevel.Level_10_1,
				FeatureLevel.Level_10_0
			};
			D3D11.D3D11CreateDevice((IDXGIAdapter?)null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, featureLevels, out _device, out _context).CheckError();
			using IDXGIDevice iDXGIDevice = _device.QueryInterface<IDXGIDevice>();
			using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
			_factory = iDXGIAdapter.GetParent<IDXGIFactory2>();
			_dcomp = DComp.DCompositionCreateDevice<IDCompositionDevice>(iDXGIDevice);
			ReadOnlyMemory<byte> readOnlyMemory = Compiler.Compile("Texture2D tex : register(t0);\nSamplerState smp : register(s0);\nstruct VSIn { float2 pos : POSITION; float2 uv : TEXCOORD0; };\nstruct PSIn { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };\nPSIn VS(VSIn i) { PSIn o; o.pos = float4(i.pos, 0, 1); o.uv = i.uv; return o; }\nfloat4 PS(PSIn i) : SV_TARGET { return tex.Sample(smp, i.uv); }", "VS", "genie", "vs_4_0");
			ReadOnlyMemory<byte> readOnlyMemory2 = Compiler.Compile("Texture2D tex : register(t0);\nSamplerState smp : register(s0);\nstruct VSIn { float2 pos : POSITION; float2 uv : TEXCOORD0; };\nstruct PSIn { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };\nPSIn VS(VSIn i) { PSIn o; o.pos = float4(i.pos, 0, 1); o.uv = i.uv; return o; }\nfloat4 PS(PSIn i) : SV_TARGET { return tex.Sample(smp, i.uv); }", "PS", "genie", "ps_4_0");
			_vs = _device.CreateVertexShader(readOnlyMemory.Span);
			_ps = _device.CreatePixelShader(readOnlyMemory2.Span);
			_layout = _device.CreateInputLayout(new InputElementDescription[2]
			{
				new InputElementDescription("POSITION", 0u, Vortice.DXGI.Format.R32G32_Float, 0u, 0u),
				new InputElementDescription("TEXCOORD", 0u, Vortice.DXGI.Format.R32G32_Float, 8u, 0u)
			}, readOnlyMemory.Span);
			_sampler = _device.CreateSamplerState(new SamplerDescription
			{
				Filter = Filter.Anisotropic,
				AddressU = TextureAddressMode.Clamp,
				AddressV = TextureAddressMode.Clamp,
				AddressW = TextureAddressMode.Clamp,
				MaxAnisotropy = 8u,
				MaxLOD = float.MaxValue,
				ComparisonFunc = ComparisonFunction.Never
			});
			_vertexBuffer = _device.CreateBuffer((uint)(_vertices.Length * Marshal.SizeOf<GenieMesh.Vertex>()), BindFlags.VertexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write);
			Log.Info($"Genie effect: Direct3D {_device.FeatureLevel}");
			return true;
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Genie effect: the graphics card cannot be used");
			ReleaseDevice();
			if (RenderRestartPolicy.IsRenderFailure(ex))
			{
				NotifyDeviceLost();
			}
			return false;
		}
	}

	private static void NotifyDeviceLost()
	{
		try
		{
			DeviceLost?.Invoke();
		}
		catch (Exception)
		{
		}
	}

	private void ReleaseDevice()
	{
		_vertexBuffer?.Dispose();
		_sampler?.Dispose();
		_layout?.Dispose();
		_ps?.Dispose();
		_vs?.Dispose();
		_dcomp?.Dispose();
		_factory?.Dispose();
		_context?.Dispose();
		_device?.Dispose();
		_vertexBuffer = null;
		_sampler = null;
		_layout = null;
		_ps = null;
		_vs = null;
		_dcomp = null;
		_factory = null;
		_context = null;
		_device = null;
	}

	private void Play(GenieJob job)
	{
		ID3D11Device device = _device;
		ID3D11DeviceContext context = _context;
		RECT area = job.Area;
		GenieCapture capture = job.Capture;
		using IDXGISwapChain1 iDXGISwapChain = _factory.CreateSwapChainForComposition(device, new SwapChainDescription1
		{
			Width = (uint)area.Width,
			Height = (uint)area.Height,
			Format = Vortice.DXGI.Format.B8G8R8A8_UNorm,
			BufferCount = 2u,
			BufferUsage = Usage.RenderTargetOutput,
			SampleDescription = new SampleDescription(1u, 0u),
			SwapEffect = SwapEffect.FlipSequential,
			AlphaMode = AlphaMode.Premultiplied,
			Scaling = Scaling.Stretch,
			Flags = SwapChainFlags.FrameLatencyWaitableObject
		});
		using IDXGISwapChain2 iDXGISwapChain2 = iDXGISwapChain.QueryInterface<IDXGISwapChain2>();
		iDXGISwapChain2.MaximumFrameLatency = 1u;
		nint frameLatencyWaitableObject = iDXGISwapChain2.FrameLatencyWaitableObject;
		using ID3D11Texture2D resource = iDXGISwapChain.GetBuffer<ID3D11Texture2D>(0u);
		using ID3D11RenderTargetView iD3D11RenderTargetView = device.CreateRenderTargetView(resource);
		Texture2DDescription description = new Texture2DDescription
		{
			Width = (uint)capture.Width,
			Height = (uint)capture.Height,
			MipLevels = 0u,
			ArraySize = 1u,
			Format = Vortice.DXGI.Format.B8G8R8A8_UNorm,
			SampleDescription = new SampleDescription(1u, 0u),
			Usage = ResourceUsage.Default,
			BindFlags = (BindFlags.ShaderResource | BindFlags.RenderTarget),
			MiscFlags = ResourceOptionFlags.GenerateMips
		};
		using ID3D11Texture2D resource2 = device.CreateTexture2D(in description);
		context.UpdateSubresource(capture.Pixels, resource2, 0u, (uint)(capture.Width * 4));
		using ID3D11ShaderResourceView iD3D11ShaderResourceView = device.CreateShaderResourceView(resource2);
		context.GenerateMips(iD3D11ShaderResourceView);
		job.View = iD3D11ShaderResourceView;
		_dcomp.CreateTargetForHwnd(job.Window, true, out var target).CheckError();
		using IDCompositionVisual iDCompositionVisual = _dcomp.CreateVisual();
		try
		{
			iDCompositionVisual.SetContent(iDXGISwapChain);
			target.SetRoot(iDCompositionVisual);
			Draw(job, job.Expand ? 1 : 0, iD3D11RenderTargetView, area);
			iDXGISwapChain.Present(1u, PresentFlags.None);
			_dcomp.Commit();
			_dcomp.WaitForCommitCompletion();
			job.Post(job.Started);
			Stopwatch stopwatch = Stopwatch.StartNew();
			long num = ThreadCpuTicks();
			int num2 = 0;
			double num3;
			do
			{
				WaitForSingleObject(frameLatencyWaitableObject, 100u);
				num2++;
				num3 = Math.Min(1.0, stopwatch.Elapsed.TotalMilliseconds / (double)job.DurationMs);
				double num4 = AppleMotion.Genie(num3, job.Expand);
				Draw(job, job.Expand ? (1.0 - num4) : num4, iD3D11RenderTargetView, area);
				iDXGISwapChain.Present(1u, PresentFlags.None);
			}
			while (!(num3 >= 1.0));
			if (WindowTracker.Diagnostics)
			{
				Log.Info($"Genie: {num2} frames in {stopwatch.ElapsedMilliseconds} ms, thread CPU {(ThreadCpuTicks() - num) / 10000} ms");
			}
			job.Post(job.Finished);
			if (job.LingerMs > 0)
			{
				Thread.Sleep(job.LingerMs);
				return;
			}
			context.ClearRenderTargetView(iD3D11RenderTargetView, new Color4(0f, 0f, 0f, 0f));
			iDXGISwapChain.Present(1u, PresentFlags.None);
		}
		finally
		{
			target?.SetRoot(null);
			_dcomp.Commit();
			target?.Dispose();
			job.Post(job.Ended);
		}
	}

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentThread();

	[DllImport("kernel32.dll")]
	private static extern bool GetThreadTimes(nint thread, out long creation, out long exit, out long kernel, out long user);

	private static long ThreadCpuTicks()
	{
		if (!GetThreadTimes(GetCurrentThread(), out var _, out var _, out var kernel, out var user))
		{
			return 0L;
		}
		return kernel + user;
	}

	private void Draw(GenieJob job, double p, ID3D11RenderTargetView renderTarget, RECT area)
	{
		ID3D11DeviceContext? context = _context;
		GenieMesh.Compute(job.Capture.Bounds, job.Target, job.Edge, p, area, _vertices);
		MappedSubresource mappedSubresource = context.Map(_vertexBuffer, MapMode.WriteDiscard);
		_vertices.AsSpan().CopyTo(mappedSubresource.AsSpan<GenieMesh.Vertex>(_vertices.Length));
		context.Unmap(_vertexBuffer, 0u);
		context.OMSetRenderTargets(renderTarget);
		context.ClearRenderTargetView(renderTarget, new Color4(0f, 0f, 0f, 0f));
		context.RSSetViewport(0f, 0f, area.Width, area.Height);
		context.IASetPrimitiveTopology(PrimitiveTopology.TriangleStrip);
		context.IASetInputLayout(_layout);
		context.IASetVertexBuffer(0u, _vertexBuffer, (uint)Marshal.SizeOf<GenieMesh.Vertex>());
		context.VSSetShader(_vs);
		context.PSSetShader(_ps);
		context.PSSetSampler(0u, _sampler);
		context.PSSetShaderResource(0u, job.View);
		context.Draw((uint)_vertices.Length, 0u);
	}
}
