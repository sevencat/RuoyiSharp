namespace ruoyisharp.common.service;

public interface ISysDictDataApi
{
	Task<Dictionary<string, string>> SelectDictLabelMap(string dictType);
}