namespace Serious;

/// <summary>What you can do when you press E on someone. Add your own the same way.</summary>
public sealed class DefaultActions : SeriousContent
{
	public override int Order => 0;

	public override void Register()
	{
		PersonActions.Add( new PersonAction
		{
			Id = "introduce",
			Label = "Introduce yourself",
			Icon = "handshake",
			Order = 10,
			Run = ( who, them ) =>
			{
				them.Learn( who.Data.Id, who.Data.FullName() );
				who.Notify( "You introduced yourself", "handshake" );
				them.Notify( $"This is {who.Data.FullName()}", "handshake" );
			}
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "share_number",
			Label = "Give your number",
			Icon = "contact_phone",
			Order = 11,
			Run = ( who, them ) =>
			{
				them.AddContact( who.Data.FullName(), who.Data.Phone );
				them.Learn( who.Data.Id, who.Data.FullName() );
				who.Notify( "You gave them your number", "contact_phone" );
				them.Notify( $"{who.Data.FullName()} gave you their number: {who.Data.Phone}", "contact_phone" );
			}
		} );

		// Medical
		PersonActions.Add( new PersonAction
		{
			Id = "treat",
			Label = "Bandage them",
			Icon = "healing",
			Order = 20,
			KeepOpen = true,
			Show = ( who, them ) => !them.IsDowned && them.Health < 100 && who.HasItem( "bandage" ),
			Run = ( who, them ) => who.TryTreat( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "revive",
			Label = "Revive",
			Icon = "medical_services",
			Order = 21,
			Show = ( who, them ) => them.IsDowned,
			Run = ( who, them ) =>
			{
				// Without the training or the kit this only explains what's missing, so don't make them wait for it
				if ( !who.Can( Perm.Revive ) || !who.HasItem( "medkit" ) )
				{
					who.TryRevive( them );
					return;
				}

				who.Progress( "Reviving", 6, () => { if ( them.IsValid() ) who.TryRevive( them ); }, them );
			}
		} );

		// Police
		PersonActions.Add( new PersonAction
		{
			Id = "cuff",
			LabelFor = ( who, them ) => them.IsCuffed ? "Take off handcuffs" : "Handcuff",
			Icon = "link",
			Order = 30,
			KeepOpen = true,
			Show = ( who, them ) => who.Can( Perm.Cuff ),
			Run = ( who, them ) => who.ToggleCuffs( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "escort",
			LabelFor = ( who, them ) => them.EscortedBy == who ? "Let go" : "Take by the arm",
			Icon = "directions_walk",
			Order = 31,
			Show = ( who, them ) => who.Can( Perm.Cuff ) || who.Can( Perm.Revive ),
			Run = ( who, them ) => who.ToggleEscort( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "vehicle",
			Label = "Put in vehicle",
			Icon = "airport_shuttle",
			Order = 32,
			Show = ( who, them ) => who.Can( Perm.Cuff ) || who.Can( Perm.Revive ),
			Run = ( who, them ) => who.PutInVehicle( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "search",
			Label = "Search",
			Icon = "search",
			Order = 33,
			KeepOpen = true,
			Show = ( who, them ) => who.Can( Perm.Search ),
			Run = ( who, them ) => who.SearchPerson( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "seize",
			Label = "Seize illegal items",
			Icon = "front_hand",
			Order = 34,
			KeepOpen = true,
			Show = ( who, them ) => who.Can( Perm.Search ),
			Run = ( who, them ) => who.Seize( them )
		} );

		// Work
		PersonActions.Add( new PersonAction
		{
			Id = "bill",
			Label = "Send a bill",
			Icon = "receipt_long",
			Order = 39,
			Show = ( who, them ) => who.Can( Perm.Bill ),
			Run = ( who, them ) => who.SendBill( them )
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "staff",
			LabelFor = ( who, them ) => them.JobId == who.JobId ? "Manage as staff" : "Offer a job",
			Icon = "work",
			Order = 40,
			Show = ( who, them ) => who.Can( Perm.Manage ),
			Run = ( who, them ) => who.OpenStaffMenu( them )
		} );
	}
}
