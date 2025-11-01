using System.Reflection;
using System.Data;
using System.Text.RegularExpressions;

namespace Orm;

public class Repository<T> where T : new()
{
    private readonly Db _db;
    private readonly string _table;
    private readonly PropertyInfo _key;
    private readonly List<(PropertyInfo pi, string col, bool isKey)> _map = new();

    public Repository(Db db)
    {
        _db = db;
        var t = typeof(T);
        _table = t.GetCustomAttribute<Domain.TableAttribute>()!.Name;

        foreach (var p in t.GetProperties())
        {
            var explicitCol = p.GetCustomAttribute<Domain.ColumnAttribute>()?.Name;
            var col = !string.IsNullOrWhiteSpace(explicitCol)
                ? explicitCol!
                : ToSnakeLowerInvariant(p.Name);

            var key = p.GetCustomAttribute<Domain.KeyAttribute>() != null;
            _map.Add((p, col, key));
        }

        _key = _map.First(m => m.isKey).pi;
    }

    public async Task<List<T>> AllAsync()
    {
        using var r = await _db.QueryAsync($"select * from {_table}");
        return await MapAsync(r);
    }

    public async Task<T?> FindAsync(object id)
    {
        var keyCol = _map.First(m => m.isKey).col;
        using var r = await _db.QueryAsync(
            $"select * from {_table} where {keyCol}=@id",
            new() { ["id"] = id });
        return (await MapAsync(r)).FirstOrDefault();
    }

    public async Task<int> InsertAsync(T e)
    {
        var cols = _map.Where(m => !m.isKey).Select(m => m.col).ToArray();
        var pars = cols.Select(c => "@" + c).ToArray();
        var sql = $"insert into {_table} ({string.Join(",", cols)}) values ({string.Join(",", pars)})";
        return await _db.ExecAsync(sql, ToParams(e, includeKey: false));
    }

    public async Task<int> UpdateAsync(T e)
    {
        var set = string.Join(",", _map.Where(m => !m.isKey).Select(m => $"{m.col}=@{m.col}"));
        var key = _map.First(m => m.isKey).col;
        var sql = $"update {_table} set {set} where {key}=@{key}";
        return await _db.ExecAsync(sql, ToParams(e, includeKey: true));
    }

    public async Task<int> DeleteAsync(object id)
    {
        var key = _map.First(m => m.isKey).col;
        return await _db.ExecAsync($"delete from {_table} where {key}=@id", new() { ["id"] = id });
    }

    private Dictionary<string, object> ToParams(T e, bool includeKey)
    {
        var d = new Dictionary<string, object>();
        foreach (var (pi, col, isKey) in _map)
        {
            if (includeKey || !isKey)
            {
                var val = pi.GetValue(e);
                d[col] = val ?? DBNull.Value;
            }
        }
        return d;
    }

    private static async Task<List<T>> MapAsync(IDataReader r)
    {
        var list = new List<T>();
        var dr = (System.Data.Common.DbDataReader)r;
        var t = typeof(T);
        var props = t.GetProperties();

        var cols = Enumerable.Range(0, r.FieldCount)
            .ToDictionary(i => r.GetName(i), i => i, StringComparer.OrdinalIgnoreCase);


        var propToCol = props.ToDictionary(
            p => p,
            p =>
            {
                var explicitCol = p.GetCustomAttribute<Domain.ColumnAttribute>()?.Name;
                return !string.IsNullOrWhiteSpace(explicitCol)
                    ? explicitCol!
                    : ToSnakeLowerInvariant(p.Name);
            });

        while (await dr.ReadAsync())
        {
            var o = new T();
            foreach (var p in props)
            {
                var col = propToCol[p];
                if (cols.TryGetValue(col, out var idx) && !dr.IsDBNull(idx))
                {
                    var targetType = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                    var raw = dr.GetValue(idx);

                    object? value;
                    if (targetType.IsEnum)
                        value = Enum.ToObject(targetType, raw);
                    else
                        value = Convert.ChangeType(raw, targetType);

                    p.SetValue(o, value);
                }
            }
            list.Add(o);
        }
        dr.Close();
        return list;
    }


    private static string ToSnakeLowerInvariant(string name)
    {

        var snake = Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2");
        return snake.ToLowerInvariant();
    }
}
