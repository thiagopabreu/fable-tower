using System.Text.Json;
using Godot;

/// <summary>Leitor de JSON que informa o caminho completo do campo ausente ou inválido.</summary>
internal readonly struct VfxReader(JsonElement element, string path)
{
	public static VfxReader Root(string json, string source)
	{
		try
		{
			return new VfxReader(JsonSerializer.Deserialize<JsonElement>(json), source);
		}
		catch (JsonException error)
		{
			throw new InvalidOperationException($"{source}: invalid JSON ({error.Message}).");
		}
	}

	public JsonElement Raw => element;

	public bool Has(string key) =>
		element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) && value.ValueKind != JsonValueKind.Null;

	public VfxReader At(string key) => new(Require(key, JsonValueKind.Undefined), $"{path}/{key}");

	public double Num(string key)
	{
		var value = Require(key, JsonValueKind.Number);
		return value.GetDouble();
	}

	public string Str(string key) => Require(key, JsonValueKind.String).GetString();

	public bool Bool(string key) => Require(key, JsonValueKind.True, JsonValueKind.False).GetBoolean();

	public Vector2 Vec(string key) => At(key).AsVec();

	public Vector2 AsVec()
	{
		var items = Items();
		if (items.Length != 2 || items[0].Raw.ValueKind != JsonValueKind.Number || items[1].Raw.ValueKind != JsonValueKind.Number)
			throw Fail("expected [x, y]");
		return new Vector2((float)items[0].Raw.GetDouble(), (float)items[1].Raw.GetDouble());
	}

	public VfxReader[] Items()
	{
		if (element.ValueKind != JsonValueKind.Array)
			throw Fail("expected an array");
		var result = new VfxReader[element.GetArrayLength()];
		int i = 0;
		foreach (var item in element.EnumerateArray())
			result[i] = new VfxReader(item, $"{path}[{i++}]");
		return result;
	}

	public VfxReader[] List(string key) => At(key).Items();

	public double[] Nums(string key) => List(key).Select(item =>
		item.Raw.ValueKind == JsonValueKind.Number ? item.Raw.GetDouble() : throw item.Fail("expected a number")).ToArray();

	public string[] Strs(string key) => List(key).Select(item =>
		item.Raw.ValueKind == JsonValueKind.String ? item.Raw.GetString() : throw item.Fail("expected a string")).ToArray();

	public Vector2[] Vecs(string key) => List(key).Select(item => item.AsVec()).ToArray();

	public InvalidOperationException Fail(string problem) => new($"{path}: {problem}.");

	private JsonElement Require(string key, params JsonValueKind[] kinds)
	{
		if (!Has(key))
			throw new InvalidOperationException($"{path}: missing field '{key}'.");
		var value = element.GetProperty(key);
		if (kinds.Length > 0 && kinds[0] != JsonValueKind.Undefined && Array.IndexOf(kinds, value.ValueKind) < 0)
			throw new InvalidOperationException($"{path}/{key}: expected {kinds[0]}.");
		return value;
	}
}
