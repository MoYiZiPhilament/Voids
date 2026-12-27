using VoidsLibrary.Generation;

namespace VoidsWeb.Api;

/// <summary>当前 Web 服务最近生成的结果 / Recent results for this web server instance.</summary>
internal sealed class ResultStore
{
    private const int Capacity = 20;
    private readonly OrderedDictionary<Guid, GenerateResponse> _results = [];

    public GenerateResponse Add(ChartResult result)
    {
        var chart = new GenerateResponse(Guid.NewGuid(), result.Method, result.Count, result.Text);

        // 写入和淘汰共用一把锁，按插入顺序保留最近的结果 / Insert and evict in order under one lock.
        lock (_results)
        {
            _results.Add(chart.Id, chart);
            if (_results.Count > Capacity)
            {
                _results.RemoveAt(0);
            }
        }

        return chart;
    }

    public GenerateResponse? Find(Guid id)
    {
        lock (_results)
        {
            return _results.GetValueOrDefault(id);
        }
    }
}
