namespace ruoc.common.entity;

public class PageQuery2
{
	public int? PageSize { get; set; }

	public int? PageNum { get; set; }

	public string OrderByColumn { get; set; }

	public string IsAsc { get; set; }

	/**
     * 当前记录起始索引 默认值
     */
	public const int DEFAULT_PAGE_NUM = 1;

	/**
	 * 每页显示记录数 默认值（默认 20 条，避免一次拉全表）
	 */
	public const int DEFAULT_PAGE_SIZE = 20;

	/// <summary>
	/// 每页最大条数上限，超出按上限截断，防止恶意/误传超大分页参数拖垮数据库
	/// </summary>
	public const int MAX_PAGE_SIZE = 500;

	public PageQuery2(int page, int pageSize = 20)
	{
		this.PageNum = page;
		this.PageSize = pageSize;
	}

	public PageQuery2()
	{
	}
}