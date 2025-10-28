using OpenSearch.Client;
using SearchService.Options;   
using SearchService.Models;    

public class TxSearchRepo
{
    private readonly OpenSearchClient _os;
    private readonly OSOptions _opt;
    public TxSearchRepo(OpenSearchClient os, Microsoft.Extensions.Options.IOptions<OSOptions> opt)
    { _os = os; _opt = opt.Value; }

    public async Task<object> SearchAsync(string? query, string? type, DateTime? from, DateTime? to, int page, int size)
    {
        var must = new List<QueryContainer>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            must.Add(new QueryStringQuery {
                Fields = new Field[] { "NameOrig^2", "NameDest^2", "Type" },
                Query = query
            });
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            must.Add(new TermQuery { Field = "Type.keyword", Value = type });
        }
        if (from.HasValue || to.HasValue)
        {
            must.Add(new DateRangeQuery {
                Field = "CreatedAt",
                GreaterThanOrEqualTo = from,   
                LessThanOrEqualTo    = to
            });
        }

        var resp = await _os.SearchAsync<TxDoc>(s => s
            .Index(_opt.Index)
            .Query(q => must.Count == 0 ? q.MatchAll() : q.Bool(b => b.Must(must.ToArray())))
            .Sort(ss => ss.Descending(f => f.CreatedAt))
            .From(Math.Max(0, (page - 1) * size))
            .Size(size)
        );

        return new {
            total = resp.Total,
            hits = resp.Hits.Select(h => new { id = h.Id, source = h.Source })
        };
    }

    public async Task<object> SummaryAsync(DateTime? from, DateTime? to)
    {
        QueryContainer query = (from.HasValue || to.HasValue)
            ? new DateRangeQuery {
                Field = "CreatedAt",
                GreaterThanOrEqualTo = from,   
                LessThanOrEqualTo    = to
              }
            : new MatchAllQuery();

        var resp = await _os.SearchAsync<TxDoc>(s => s
            .Index(_opt.Index)
            .Size(0)
            .Query(_ => query)
            .Aggregations(a => a
                .Sum("sum_amount", sa => sa.Field(f => f.Amount))
                .Average("avg_amount", aa => aa.Field(f => f.Amount))  
                .Terms("by_type", t => t.Field("Type.keyword").Size(10))
                .Terms("by_decision", t => t.Field("ModelDecision.keyword").Size(10))
            )
        );


        var aggs = resp.Aggregations;
        var byTypeBuckets = aggs.Terms("by_type")?.Buckets
                            ?? Enumerable.Empty<KeyedBucket<string>>();
        var byDecisionBuckets = aggs.Terms("by_decision")?.Buckets
                            ?? Enumerable.Empty<KeyedBucket<string>>();
        return new {
            total = resp.Total,
            sumAmount = aggs.Sum("sum_amount")?.Value,
            avgAmount = aggs.Average("avg_amount")?.Value,
            byType = byTypeBuckets.Select(b => new { key = b.Key, count = b.DocCount }),
            byDecision = byDecisionBuckets.Select(b => new { key = b.Key, count = b.DocCount }),
        };
    }

    public async Task<object> TopDestAsync(DateTime? from, DateTime? to, int size)
    {
        QueryContainer query = (from.HasValue || to.HasValue)
            ? new DateRangeQuery {
                Field = "CreatedAt",
                GreaterThanOrEqualTo = from,
                LessThanOrEqualTo    = to
              }
            : new MatchAllQuery();

        var resp = await _os.SearchAsync<TxDoc>(s => s
            .Index(_opt.Index)
            .Size(0)
            .Query(_ => query)
            .Aggregations(a => a.Terms("top_dest", t => t.Field("NameDest.keyword").Size(size)))
        );

        var buckets = resp.Aggregations.Terms("top_dest")?.Buckets ?? [];
        return buckets.Select(b => new { nameDest = b.Key, count = b.DocCount });
    }

    public async Task<object> TimeSeriesAsync(DateTime? from, DateTime? to, string interval)
    {
        QueryContainer query = (from.HasValue || to.HasValue)
            ? new DateRangeQuery {
                Field = "CreatedAt",
                GreaterThanOrEqualTo = from,
                LessThanOrEqualTo    = to
              }
            : new MatchAllQuery();

        var resp = await _os.SearchAsync<TxDoc>(s => s
            .Index(_opt.Index)
            .Size(0)
            .Query(_ => query)
            .Aggregations(a => a
                .DateHistogram("by_time", dh => dh
                    .Field(f => f.CreatedAt)
                    .FixedInterval(interval)  
                    .MinimumDocumentCount(0)
                )
                .Sum("sum_amount", sa => sa.Field(f => f.Amount))
            )
        );

        var ts = resp.Aggregations.DateHistogram("by_time")?.Buckets ?? [];
        return ts.Select(b => new {
            bucket = b.KeyAsString,
            count = b.DocCount,
            sumAmount = b.Sum("sum_amount")?.Value
        });
    }
}
