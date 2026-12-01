using System.Reflection;
using System.Runtime.Serialization;
using Utf8Json;
using Utf8Json.Resolvers;

namespace SkeletonOverhaul.Data.Json;

/// <summary>
/// Base class for objects that can be serialized to and from JSON via Utf8Json.
/// </summary>
internal abstract class JsonObject
{
    [IgnoreDataMember]
    private Type? _catchedType;

    [IgnoreDataMember]
    private Type CatchedType
    {
        get
        {
            if (_catchedType == null)
            {
                _catchedType = GetType();
            }

            return _catchedType;
        }
    }

    /// <summary>
    /// Gets the JSON resolver used when serializing and deserializing this object.
    /// Defaults to <see cref="StandardResolver.AllowPrivateCamelCase"/>.
    /// </summary>
    [IgnoreDataMember]
    protected virtual IJsonFormatterResolver Resolver => StandardResolver.AllowPrivateCamelCase;

    /// <summary>
    /// Called before the object is serialized, allowing derived classes to prepare state.
    /// </summary>
    protected virtual void OnSerialize() { }

    /// <summary>
    /// Called after the object has been deserialized, allowing derived classes to normalize state.
    /// </summary>
    protected virtual void OnDeserialize() { }

    /// <summary>
    /// Serializes this object to a pretty-printed JSON string using <see cref="Resolver"/>.
    /// </summary>
    /// <returns>The JSON representation of the object.</returns>
    internal string Serialize()
    {
        OnSerialize();
        var bytes = JsonSerializer.NonGeneric.Serialize(CatchedType, this, Resolver);
        return JsonSerializer.PrettyPrint(bytes);
    }

    /// <summary>
    /// Deserializes the given JSON string into this instance, copying matching writable
    /// properties. If <paramref name="json"/> is null or whitespace, defaults from a fresh
    /// instance are applied instead. Failures are silently ignored.
    /// </summary>
    /// <param name="json">The JSON to deserialize.</param>
    internal void Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            var newObj = (JsonObject?)Activator.CreateInstance(CatchedType)!;
            if (CopyProperties(newObj))
            {
                OnDeserialize();
            }

            return;
        }

        try
        {
            var obj = (JsonObject?)JsonSerializer.NonGeneric.Deserialize(CatchedType, json, Resolver);
            if (obj != null && CopyProperties(obj))
            {
                OnDeserialize();
            }
        }
        catch { }
    }

    /// <summary>
    /// Copies all writable instance properties from <paramref name="from"/> into this instance.
    /// </summary>
    /// <param name="from">The source object to copy from.</param>
    /// <returns><c>true</c> if the types matched and properties were copied; otherwise <c>false</c>.</returns>
    private bool CopyProperties(JsonObject from)
    {
        var type = from.CatchedType;
        if (type != CatchedType)
            return false;

        var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.GetProperty);
        foreach (var property in properties)
        {
            if (!property.CanWrite)
                continue;

            property.SetValue(this, property.GetValue(from));
        }

        return true;
    }
}