using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PeachtreeBus.Serialization;

/// <summary>
/// An abstract class that makes it very easy to define a converter for our custom types.
/// </summary>
/// <typeparam name="TDomain"></typeparam>
/// <typeparam name="TSystem"></typeparam>
/// <param name="toDomain"></param>
/// <param name="toSystem"></param>
public abstract class PeachtreeBusJsonConverter<TDomain, TSystem>(
    Func<TSystem?, TDomain> toDomain,
    Func<TDomain?, TSystem> toSystem) : JsonConverter<TDomain>
{
    private readonly JsonConverter<TSystem> _converter =
        (JsonConverter<TSystem>)JsonSerializerOptions.Default.GetConverter(typeof(TSystem));

    public override TDomain? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return toDomain(_converter.Read(ref reader, typeof(TSystem), options));
    }

    public override void Write(Utf8JsonWriter writer, TDomain value, JsonSerializerOptions options)
    {
        _converter.Write(writer, toSystem(value), options);
    }
}
