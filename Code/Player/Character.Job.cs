namespace Serious;

/// <summary>Having a job, and moving up in it.</summary>
public sealed partial class Character
{
	/// <summary>Where they are in the job's list of ranks. 0 is the lowest.</summary>
	[Sync( SyncFlags.FromHost )] public int Rank { get; set; }

	/// <summary>Server: gives them a job, at the rank they last had in it. Doesn't check whether they're allowed.</summary>
	public void SetJob( string jobId )
	{
		var job = Jobs.Get( jobId );
		if ( Data is null || job is null ) return;

		EndDuty();
		JobId = job.Id;
		Data.Job = job.Id;
		Rank = job.ClampRank( Data.Ranks.TryGetValue( job.Id, out var rank ) ? rank : 0 );
		MarkDirty();
		Hooks.JobChanged.Run( this );
	}

	/// <summary>Server: promotes or demotes them in the job they have now.</summary>
	public void SetRank( int rank )
	{
		if ( Data is null || Job is not { } job || job.Ranks.Count == 0 ) return;

		rank = job.ClampRank( rank );
		if ( rank == Rank ) return;

		var up = rank > Rank;
		Rank = rank;
		Data.Ranks[job.Id] = rank;
		MarkDirty();
		Notify( up ? $"You've been promoted to {job.RankName( rank )}" : $"You've been moved down to {job.RankName( rank )}", up ? "military_tech" : "trending_down" );
		Hooks.JobChanged.Run( this );
	}

	/// <summary>Server: lets them take a job that's by hire only.</summary>
	public void Hire( string jobId )
	{
		if ( Data is null || Jobs.Get( jobId ) is null || Data.HiredFor.Contains( jobId ) ) return;
		Data.HiredFor.Add( jobId );
		MarkDirty();
	}

	/// <summary>Server: undoes a hire, and forgets their rank.</summary>
	public void Fire( string jobId )
	{
		if ( Data is null ) return;

		Data.HiredFor.Remove( jobId );
		Data.Ranks.Remove( jobId );
		MarkDirty();

		if ( JobId != jobId ) return;

		SetJob( "civilian" );
		Notify( $"You no longer work as {Jobs.Get( jobId )?.Name ?? jobId}", "work_off" );
	}

	/// <summary>Server: the boss's menu for someone who works for them, or could.</summary>
	public void OpenStaffMenu( Character them )
	{
		if ( Job is not { } job || them?.Data is null ) return;

		// Checked again on every click: a lot can change while a menu is open
		bool Boss() => Can( Perm.Manage ) && JobId == job.Id && them.IsValid() && them.Data is not null;
		bool Mine() => Boss() && them.JobId == job.Id && them.Rank < Rank;

		if ( them.JobId != job.Id )
		{
			ShowMenu( job.Name, new[]
			{
				new MenuOption( $"Offer a job as {job.RankName( 0 )}", () =>
				{
					if ( !Boss() ) return;

					Notify( "You made them an offer", "work" );
					them.Confirm( "Job offer", $"{them.NameFor( this )} wants to hire you as {job.RankName( 0 )}.", () =>
					{
						if ( them.Data is null ) return;

						them.Hire( job.Id );
						them.SetJob( job.Id );
						them.Notify( $"You now work as {job.Name}. Clock in at your workplace.", "work" );

						if ( Data is not null )
							Notify( $"{NameFor( them )} took the job", "work" );
					}, near: this );
				}, icon: "person_add" )
			}, them );
			return;
		}

		if ( them.Rank >= Rank )
		{
			Notify( "They don't answer to you", "error" );
			return;
		}

		var rows = new List<MenuOption>();

		if ( them.Rank + 1 < Rank )
			rows.Add( new MenuOption( $"Promote to {job.RankName( them.Rank + 1 )}", () => { if ( Mine() && them.Rank + 1 < Rank ) them.SetRank( them.Rank + 1 ); }, icon: "military_tech" ) );

		if ( them.Rank > 0 )
			rows.Add( new MenuOption( $"Move down to {job.RankName( them.Rank - 1 )}", () => { if ( Mine() ) them.SetRank( them.Rank - 1 ); }, icon: "trending_down" ) );

		rows.Add( new MenuOption( "Fire", () => { if ( Mine() ) them.Fire( job.Id ); }, icon: "person_remove" ) );
		ShowMenu( $"{NameFor( them )}, {job.RankName( them.Rank )}", rows, them );
	}
}
