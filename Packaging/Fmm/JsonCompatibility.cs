using System;
using System.Collections.Generic;
using System.Text.Json;

namespace DynastyCOT.Fmm
{
    // Preserve the primitive Dictionary/list shapes expected by existing COT
    // settings readers when porting them away from System.Web.Extensions.
    public sealed class JavaScriptSerializer
    {
        public int MaxJsonLength {get;set;}=2097152;
        public int RecursionLimit {get;set;}=100;
        private object Convert(JsonElement value)
        {
            switch(value.ValueKind){
                case JsonValueKind.Object:var dictionary=new Dictionary<string,object>(StringComparer.Ordinal);foreach(var property in value.EnumerateObject())if(!dictionary.TryAdd(property.Name,Convert(property.Value)))throw new ArgumentException("Duplicate JSON property: "+property.Name);return dictionary;
                case JsonValueKind.Array:var list=new List<object>();foreach(var item in value.EnumerateArray())list.Add(Convert(item));return list.ToArray();
                case JsonValueKind.String:return value.GetString();case JsonValueKind.True:return true;case JsonValueKind.False:return false;case JsonValueKind.Null:return null;
                case JsonValueKind.Number:if(value.TryGetInt32(out int integer))return integer;if(value.TryGetInt64(out long wide))return wide;return value.GetDouble();
                default:throw new ArgumentException("Unsupported JSON value.");
            }
        }
        public object DeserializeObject(string text)
        {if(text==null||text.Length>MaxJsonLength)throw new ArgumentException("JSON input exceeds its limit.");using(var doc=JsonDocument.Parse(text,new JsonDocumentOptions{MaxDepth=RecursionLimit}))return Convert(doc.RootElement);}
        public T Deserialize<T>(string text)
        {
            object result=DeserializeObject(text);if(result is T typed)return typed;
            return JsonSerializer.Deserialize<T>(text,new JsonSerializerOptions{IncludeFields=true,PropertyNameCaseInsensitive=true,MaxDepth=RecursionLimit});
        }
        public string Serialize(object value)
        {string text=JsonSerializer.Serialize(value,new JsonSerializerOptions{IncludeFields=true,MaxDepth=RecursionLimit});if(text.Length>MaxJsonLength)throw new ArgumentException("JSON output exceeds its limit.");return text;}
    }
}
