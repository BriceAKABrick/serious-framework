namespace Serious;

/// <summary>What can be made, and where. "workbench" is the bench at the mechanic's.</summary>
public sealed class DefaultRecipes : SeriousContent
{
	public override int Order => 0;

	public override void Register()
	{
		Recipes.Add( new Recipe
		{
			Id = "repair_kit",
			Bench = "workbench",
			Needs = new() { ["scrap_metal"] = 5 },
			Makes = new() { ["repair_kit"] = 1 },
			Seconds = 8,
			Permission = Perm.Mechanic
		} );

		Recipes.Add( new Recipe
		{
			Id = "lockpick",
			Bench = "workbench",
			Needs = new() { ["scrap_metal"] = 2 },
			Makes = new() { ["lockpick"] = 1 },
			Seconds = 6
		} );
	}
}
