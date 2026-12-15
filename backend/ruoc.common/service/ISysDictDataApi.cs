namespace ruoc.common.service;

public interface ISysDictDataApi
{
	Task<Dictionary<string, string>> SelectDictLabelMap(string dictType);
}