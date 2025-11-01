using System.Text.RegularExpressions;
using System.Collections;
using System.Reflection;

namespace Templating;

public class TemplateEngine
{
    // {{Var}} eşleşmesi
    private static readonly Regex VarRx = new(@"\{\{\s*([A-Za-z0-9_\.]+)\s*\}\}", RegexOptions.Compiled);

    // {{#if Cond}} ... {{/if}}
    private static readonly Regex IfRx = new(@"\{\{\#if\s+([A-Za-z0-9_\.]+)\s*\}\}([\s\S]*?)\{\{\/if\}\}", RegexOptions.Compiled);

    // {{#each Items}} ... {{/each}}   (alias yok; içerde {{this}} kullan)
    private static readonly Regex EachRx = new(@"\{\{\#each\s+([A-Za-z0-9_\.]+)\s*\}\}([\s\S]*?)\{\{\/each\}\}", RegexOptions.Compiled);

    public string Render(string template, object? model)
    {
        var ctx = ToDict(model);

        // 1) if blokları
        template = IfRx.Replace(template, m =>
        {
            var key = m.Groups[1].Value;
            var body = m.Groups[2].Value;

            var val = Resolve(ctx, key);
            var truthy = IsTruthy(val);
            return truthy ? Render(body, ctx) : string.Empty;
        });

        // 2) each blokları (alias yok, {{this}})
        template = EachRx.Replace(template, m =>
        {
            var listKey = m.Groups[1].Value;
            var body = m.Groups[2].Value;

            var listObj = Resolve(ctx, listKey);
            if (listObj is not IEnumerable enumerable || listObj is string)
                return string.Empty;

            var pieces = new List<string>();

            foreach (var item in enumerable)
            {
                // Öğeyi sözlüğe çevir, {{this}} ekle
                var itemCtx = ToDict(item);
                itemCtx["this"] = item;

                // Öğenin context’i + parent context (fallback)
                var merged = Merge(itemCtx, ctx);

                // İç gövdeyi kendi başına render et, sonra parent değişken çözümlemeleri için tekrar değişken çöz
                var inner = Render(body, merged);
                pieces.Add(inner);
            }
            return string.Join(string.Empty, pieces);
        });

        // 3) düz değişkenler
        template = VarRx.Replace(template, m =>
        {
            var key = m.Groups[1].Value;
            var val = Resolve(ctx, key);
            return val?.ToString() ?? string.Empty;
        });

        return template;
    }

    // ---- helpers ----

    private static Dictionary<string, object?> ToDict(object? obj)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (obj is null) return dict;

        // string/primitive ise doğrudan this
        var t = obj.GetType();
        if (obj is string || t.IsPrimitive || t.IsEnum || t == typeof(decimal) || t == typeof(DateTime) || t == typeof(Guid))
        {
            dict["this"] = obj;
            return dict;
        }

        // IDictionary ise key/value aktar
        if (obj is IDictionary idict)
        {
            foreach (DictionaryEntry e in idict)
                if (e.Key is not null) dict[e.Key.ToString()!] = e.Value;
            return dict;
        }

        // Public alanlar
        foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            dict[f.Name] = f.GetValue(obj);
        }

        // Public property’ler (indexer olmayanlar)
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // indexer (this[...]) ise atla
            if (p.GetIndexParameters().Length > 0) continue;
            if (!p.CanRead) continue;

            object? value;
            try
            {
                value = p.GetValue(obj, null);
            }
            catch
            {
                continue;
            }
            dict[p.Name] = value;
        }

        return dict;
    }

    private static object? Resolve(IDictionary<string, object?> ctx, string dotted)
    {

        var parts = dotted.Split('.');
        object? cur = ctx;

        foreach (var part in parts)
        {
            if (cur is IDictionary<string, object?> d)
            {
                if (!d.TryGetValue(part, out cur)) return null;
            }
            else if (cur is not null)
            {

                var t = cur.GetType();
                var p = t.GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (p is null || p.GetIndexParameters().Length > 0) return null;
                cur = p.GetValue(cur, null);
            }
            else return null;
        }
        return cur;
    }

    private static bool IsTruthy(object? v)
    {
        if (v is null) return false;
        return v switch
        {
            bool b => b,
            string s => !string.IsNullOrWhiteSpace(s),
            int i => i != 0,
            long l => l != 0,
            decimal m => m != 0,
            double d => Math.Abs(d) > double.Epsilon,
            float f => Math.Abs(f) > float.Epsilon,
            IEnumerable e => e.GetEnumerator().MoveNext(),
            _ => true
        };
    }

    private static Dictionary<string, object?> Merge(
        IDictionary<string, object?> top,
        IDictionary<string, object?> fallback)
    {
        var r = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in fallback) r[kv.Key] = kv.Value;
        foreach (var kv in top) r[kv.Key] = kv.Value;
        return r;
    }
}
