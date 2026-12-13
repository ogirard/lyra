using System.Text.Json.Serialization;
using Lyra.Core.Updates;

namespace Lyra.Web;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(UpdateInfo))]
internal sealed partial class WebJson : JsonSerializerContext;
