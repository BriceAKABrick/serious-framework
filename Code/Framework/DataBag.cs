namespace Serious;

/// <summary>
/// Your own saved values, by name. Any type that can be written as JSON works: numbers, text, lists, your own classes.
/// Characters have <see cref="Character.SetData{T}"/>, and the city has GameManager.Current.City.Custom.
/// Start your keys with the name of your add-on, like "fishing.level", so two add-ons can't use the same one.
/// </summary>
public sealed class DataBag
{
	public Dictionary<string, string> Values { get; set; } = new();

	public bool Has( string key ) => Values.ContainsKey( key );
	public void Remove( string key ) => Values.Remove( key );
	public void Set<T>( string key, T value ) => Values[key] = Json.Serialize( value );

	/// <summary>The saved value, or <paramref name="otherwise"/> if there isn't one or it's a different type now.</summary>
	public T Get<T>( string key, T otherwise = default )
	{
		return Values.TryGetValue( key, out var json ) && Json.TryDeserialize<T>( json, out var value ) ? value : otherwise;
	}
}
