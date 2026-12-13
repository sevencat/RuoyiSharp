using ImageFacade;
using ImageFacade.SdcbSimdCodecs;
using SharpBoot.Attributes;

namespace ruoyisharp.config;

/// <summary>
/// 共享图像引擎的注册。
/// </summary>
/// <remarks>
/// 后端固定用 <c>Sevencat.ImageFacade.SdcbSimdCodecsAio</c> 的 <see cref="SoftwareBackend"/>：
/// 纯托管、无原生依赖（AOT 友好），PNG / JPEG / WebP 等编解码随包自带，不需要 <c>RegisterCodec</c>。
/// </remarks>
[Configuration]
public class ImageConfig
{
	/// <summary>
	/// 进程级共享的 <see cref="ImageEngine"/>（单例）。
	/// </summary>
	/// <remarks>
	/// <see cref="ImageEngine"/> 可跨线程共享（后端本身无状态），不可共享的是 <see cref="FacadeImage"/>：
	/// 一帧一个实例、用完即 <c>Dispose</c>。
	/// 后端所有权交给引擎（<c>ownsBackend: true</c>），引擎由容器托管，随容器一起释放。
	/// </remarks>
	[Bean]
	public ImageEngine CreateImageEngine()
	{
		return new ImageEngine(new SoftwareBackend(), ownsBackend: true);
	}
}
