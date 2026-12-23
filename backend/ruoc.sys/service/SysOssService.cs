using System.Text.Json;
using SharpBoot.Attributes;
using FreeSql;
using ruoc.common.mapping;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using sevencat.common;
using ruoc.common.db.util;
using ruoc.common.entity;
using ruoc.common.exception;
using ruoc.common.oss;
using ruoc.common.util;
using ruoc.sys.bo;
using ruoc.sys.dto;
using ruoc.sys.entity.db;
using ruoc.sys.vo;

namespace ruoc.sys.service;

/// <summary>
/// OSS 对象存储业务层（对应 Java 的 <c>ISysOssService</c> / <c>SysOssServiceImpl</c>）
/// </summary>
/// <remarks>
/// 与 Java 实现的差异：
/// <list type="number">
/// <item>不再依赖 <c>sys_oss_config</c> 与 <c>OssFactory</c>，直接使用容器中已注入的 <see cref="IOssClient"/>；</item>
/// <item>保存后由 <see cref="IOssClient"/> 直接给出可访问地址，本层不再拼 URL、也不再读回文件流；</item>
/// <item>Java 的 <c>matchingUrl</c> 用于给私有桶生成带签名的临时地址，这里是直连地址，无需重写。</item>
/// </list>
/// </remarks>
[Component]
public class SysOssService(IFreeSql fsql, IObjectMapper mapper, IOssClient ossClient, IConfiguration configuration)
{
	private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

	/// <summary>
	/// JSON 序列化配置（camelCase，与 Java 序列化 ext1 的字段风格保持一致）
	/// </summary>
	private static readonly JsonSerializerOptions JsonOptions = JsonSerializerOptions.Web;

	/// <summary>
	/// 写入 <c>sys_oss.service</c> 的服务商标识（本地文件存储）
	/// </summary>
	private const string OssServiceLocal = "local";

	/// <summary>
	/// 默认允许上传的扩展名（小写、带前导点）；可通过 <c>oss:allowedExtensions</c> 逗号分隔覆盖。
	/// 刻意不包含 .html/.htm/.svg 等可在同源直接执行脚本的类型，避免存储型 XSS。
	/// </summary>
	private static readonly string[] DefaultAllowedExtensions =
	[
		".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".ico",
		".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".pdf", ".txt", ".csv", ".md",
		".zip", ".rar", ".7z", ".gz", ".tar",
		".mp3", ".wav", ".ogg", ".mp4", ".webm"
	];

	/// <summary>
	/// 读取允许上传的扩展名白名单（配置优先，未配置时使用默认白名单）。
	/// </summary>
	private HashSet<string> GetAllowedExtensions()
	{
		var configured = configuration.GetValue<string>("oss:allowedExtensions");
		var raw = configured.IsNotNullOrWhiteSpace()
			? configured.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			: DefaultAllowedExtensions;
		return raw.Select(x => x.StartsWith('.') ? x : "." + x)
			.Select(x => x.ToLowerInvariant())
			.ToHashSet();
	}

	/// <summary>
	/// 分页查询 OSS 列表（对应 Java 的 <c>queryPageList</c>）
	/// </summary>
	/// <param name="bo">查询条件</param>
	/// <param name="pageQuery">分页参数</param>
	/// <returns>OSS 分页列表（已回填上传人名称）</returns>
	public async Task<PageResult<SysOssVo>> SelectPageOssList(SysOssBo bo, PageQuery2 pageQuery)
	{
		var page = await BuildOssQuery(bo, pageQuery).ToPage(pageQuery);
		var result = page.MapTo<SysOssVo>(mapper);
		await FillCreateByName(result.Rows);
		return result;
	}

	/// <summary>
	/// 按主键集合查询 OSS（对应 Java 的 <c>listByIds</c>）
	/// </summary>
	/// <param name="ossIds">对象存储主键集合</param>
	/// <returns>OSS 集合，顺序与入参一致（已回填上传人名称）</returns>
	public async Task<List<SysOssVo>> ListByIds(List<long> ossIds)
	{
		if (ossIds == null || ossIds.Count == 0)
		{
			return [];
		}

		var rows = await fsql.Select<TSysOss>()
			.Where(x => ossIds.Contains(x.OssId))
			.ToListAsync();
		var voMap = rows.ToDictionary(x => x.OssId, x => x.MapTo<SysOssVo>(mapper));

		var list = new List<SysOssVo>();
		foreach (var ossId in ossIds)
		{
			// Java 侧并发查询后按入参顺序组装，这里保持同样的顺序
			if (voMap.TryGetValue(ossId, out var vo))
			{
				list.Add(vo);
			}
		}

		await FillCreateByName(list);
		return list;
	}

	/// <summary>
	/// 查询 OSS 详情（对应 Java 的 <c>getById</c>）
	/// </summary>
	/// <param name="ossId">对象存储主键</param>
	/// <returns>OSS 详情（已回填上传人名称）；不存在时返回 null</returns>
	public async Task<SysOssVo> GetById(long ossId)
	{
		var row = await fsql.Select<TSysOss>()
			.Where(x => x.OssId == ossId)
			.FirstAsync();
		if (row == null)
		{
			return null;
		}

		var vo = row.MapTo<SysOssVo>(mapper);
		await FillCreateByName([vo]);
		return vo;
	}

	/// <summary>
	/// 上传文件（对应 Java 的 <c>upload</c>）
	/// </summary>
	/// <param name="file">上传的文件</param>
	/// <param name="ossExt">附件扩展信息，可为空</param>
	/// <returns>上传后的 OSS 信息，其中 <c>FileName</c> 为对象键、<c>Url</c> 为访问地址</returns>
	/// <exception cref="ServiceException">文件为空时抛出</exception>
	public async Task<SysOssVo> Upload(IFormFile file, SysOssExt ossExt)
	{
		if (file == null || file.Length == 0)
		{
			throw new ServiceException("上传文件不能为空");
		}

		var originalName = Path.GetFileName(file.FileName);
		var contentType = file.ContentType;
		// 与 Java 的 substring(lastIndexOf(".")) 一致：保留前导点，如 .png
		var suffix = Path.GetExtension(originalName);
		// 扩展名白名单：上传目录由宿主同源静态挂载，必须阻止 html/svg 等可执行脚本的类型
		var normalizedSuffix = (suffix ?? string.Empty).ToLowerInvariant();
		if (normalizedSuffix.Length == 0 || !GetAllowedExtensions().Contains(normalizedSuffix))
		{
			throw new ServiceException($"不支持上传的文件类型：{(suffix.IsNullOrWhiteSpace() ? "无扩展名" : suffix)}");
		}

		OssFile saved;
		await using (var stream = file.OpenReadStream())
		{
			saved = await ossClient.SaveAsync(stream, originalName);
		}

		var ext = ossExt ?? new SysOssExt();
		ext.FileSize = file.Length;
		ext.ContentType = contentType;

		var oss = new TSysOss
		{
			FileName = saved.ObjectName,
			OriginalName = originalName,
			FileSuffix = suffix,
			Url = saved.Url,
			Ext1 = JsonSerializer.Serialize(ext, JsonOptions),
			Service = OssServiceLocal,
		};
		try
		{
			await fsql.Insert(oss).ExecuteAffrowsAsync();
		}
		catch
		{
			// 数据库写入失败时清理已落盘文件，避免产生孤儿文件
			try
			{
				await ossClient.DeleteAsync(saved.ObjectName);
			}
			catch (Exception ex)
			{
				Log.Warn(ex, "上传失败后清理文件失败：{0}", saved.ObjectName);
			}

			throw;
		}

		return oss.MapTo<SysOssVo>(mapper);
	}

	/// <summary>
	/// 下载文件（对应 Java 的 <c>download</c>）
	/// </summary>
	/// <param name="ossId">对象存储主键</param>
	/// <returns>文件内容、MIME 类型与原始文件名</returns>
	/// <exception cref="ServiceException">数据不存在时抛出</exception>
	public async Task<string> GetDownloadUrl(long ossId)
	{
		var oss = await fsql.Select<TSysOss>()
			.Where(x => x.OssId == ossId)
			.FirstAsync();
		if (oss == null)
		{
			throw new ServiceException("文件数据不存在!");
		}

		return oss.Url;
	}

	/// <summary>
	/// 批量删除 OSS 记录与对象（对应 Java 的 <c>deleteWithValidByIds</c>）
	/// </summary>
	/// <param name="ids">对象存储主键集合</param>
	/// <param name="isValid">Java 中用于是否校验的占位参数，此处保留签名以保证调用点一致</param>
	/// <returns>是否删除成功</returns>
	public async Task<bool> DeleteWithValidByIds(List<long> ids, bool isValid)
	{
		if (ids == null || ids.Count == 0)
		{
			return false;
		}

		var list = await fsql.Select<TSysOss>()
			.Where(x => ids.Contains(x.OssId))
			.ToListAsync();
		// 先删数据库记录，再删物理文件：文件删除失败只会留下孤儿文件，不会出现「记录还在但文件没了」的悬空数据
		var rows = await fsql.Delete<TSysOss>()
			.Where(x => ids.Contains(x.OssId))
			.ExecuteAffrowsAsync();
		if (rows <= 0)
		{
			return false;
		}

		foreach (var oss in list)
		{
			try
			{
				await ossClient.DeleteAsync(oss.FileName);
			}
			catch (Exception ex)
			{
				Log.Warn(ex, "删除 OSS 文件失败，记录已删除，文件可能成为孤儿：{0}", oss.FileName);
			}
		}

		return true;
	}

	/// <summary>
	/// 构造 OSS 列表查询条件（对应 Java 的 <c>buildQueryWrapper</c>）
	/// </summary>
	/// <param name="bo">筛选条件</param>
	/// <returns>OSS 列表查询对象</returns>
	private ISelect<TSysOss> BuildOssQuery(SysOssBo bo, PageQuery2 pageQuery = null)
	{
		return fsql.Select<TSysOss>()
			.WhereLike(bo.FileName, x => x.FileName)
			.WhereLike(bo.OriginalName, x => x.OriginalName)
			.WhereHasTextEq(bo.FileSuffix, x => x.FileSuffix)
			.WhereHasTextEq(bo.Url, x => x.Url)
			// Java 的时间区间参数名为 beginCreateTime / endCreateTime
			.WhereTimeRange(bo.Params, x => x.CreateTime, "beginCreateTime", "endCreateTime")
			.WhereNotNullEq(bo.CreateBy, x => x.CreateBy)
			.WhereHasTextEq(bo.Service, x => x.Service)
			.ApplyUserSort(pageQuery)
			.OrderBy(x => x.OssId);
	}

	/// <summary>
	/// 回填 OSS 列表的上传人名称（对应 Java 的 @Translation USER_ID_TO_NAME）
	/// </summary>
	/// <param name="rows">OSS 列表</param>
	private async Task FillCreateByName(List<SysOssVo> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return;
		}

		var userIds = rows.Where(x => x.CreateBy.HasValue)
			.Select(x => x.CreateBy.Value)
			.Distinct()
			.ToList();
		if (userIds.Count == 0)
		{
			return;
		}

		var users = await fsql.Select<TSysUser>()
			.Where(x => userIds.Contains(x.UserId))
			.ToListAsync(x => new { x.UserId, x.UserName });
		var userNames = users.ToDictionary(x => x.UserId, x => x.UserName);

		foreach (var row in rows)
		{
			if (row.CreateBy.HasValue && userNames.TryGetValue(row.CreateBy.Value, out var userName))
			{
				row.CreateByName = userName;
			}
		}
	}
}