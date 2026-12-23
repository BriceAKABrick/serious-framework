namespace Serious;

/// <summary>Getting work: signing on at a workplace, applying for one that hires, and running the place.</summary>
public sealed partial class Character
{
	/// <summary>Server: whether they could clock in for a job without asking anyone.</summary>
	public bool IsHiredFor( JobInfo job ) => !job.Whitelisted || Config.OpenJobs || (Data?.HiredFor.Contains( job.Id ) ?? false);

	/// <summary>Owner: asks for the desk at a shop or dealership, where the counter itself opens the shop.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestDesk( string stationId )
	{
		if ( !CanAct || Station.For<Station>( this, stationId ) is not { } station ) return;

		if ( Businesses.At( station ) is { } business )
			OpenDesk( station, business.JobId );
	}

	/// <summary>
	/// Server: everything someone can do about a job at the place they'd do it. Someone who only works here clocks in or
	/// out straight away. Anyone else gets a menu.
	/// </summary>
	public void OpenDesk( Station station, string jobId, bool quick = false )
	{
		if ( Data is null || Jobs.Get( jobId ) is not { } job ) return;

		var business = Businesses.ForJob( job.Id );
		var works = JobId == job.Id;
		var rows = new List<MenuOption>();

		// They found the place they were sent to
		if ( _deliveryId is null )
			SetObjective( "", default );

		if ( works )
		{
			var boss = Allows( job, Perm.Manage );
			if ( quick && !boss && _order is null )
			{
				ToggleDuty();
				return;
			}

			rows.Add( new MenuOption( OnDuty ? "Clock out" : "Clock in", ToggleDuty, job.RankName( Rank ), OnDuty ? "logout" : "login" ) );

			if ( boss )
			{
				var waiting = Applications( job.Id ).Count();
				rows.Add( new MenuOption( $"Applications ({waiting})", () => OpenApplications( station, job ), "Read them, call people in, and hire", "inbox" ) );

				if ( business is not null )
					AddBossRows( rows, station, business );
			}

			if ( business is null || Businesses.Data( business ).OwnerId != CharacterId )
				rows.Add( new MenuOption( "Quit", () => Confirm( "Quit this job?", job.Whitelisted ? "You'd have to apply again to come back." : "You can sign on again any time.", () => Fire( job.Id ), station ), "", "work_off" ) );
		}
		else if ( IsHiredFor( job ) )
		{
			rows.Add( new MenuOption( job.Whitelisted ? "Start work here" : $"Sign on as {job.Name}", () => TakeJob( job.Id ), job.Description, "work" ) );
		}
		else
		{
			var sent = Applications( job.Id ).Any( x => x.CharacterId == CharacterId );
			rows.Add( new MenuOption( sent ? "You've applied here" : "Apply for a job", () => Apply( station, job ), sent ? "They'll be in touch when someone has read it" : job.Description, "edit_document", sent ) );
		}

		if ( _order is not null && business is not null && _orderBusiness == business )
			rows.Insert( 0, new MenuOption( "Hand over the delivery", () => FinishOrder( business ), $"{_order.Count}x {business.GoodName( _order.Good )}", "package_2" ) );

		if ( business is not null && business.PatchUpPrice > 0 && !Businesses.Staff( business, station ).Any() )
			rows.Add( new MenuOption( $"Get the car outside patched up, ${business.PatchUpPrice:n0}", () => PatchUp( business, station ), "Enough to get it moving. A real mechanic does better, for less.", "car_repair" ) );

		if ( business is not null && Can( Perm.Mdt ) )
			rows.Add( new MenuOption( "Go over the books", () => InspectBooks( business, station ), "Police", "policy" ) );

		if ( IsAdmin && !works )
			rows.Add( new MenuOption( "Take the job", () => { Hire( job.Id ); TakeJob( job.Id ); }, "Admins only, for testing and staffing", "shield_person" ) );

		ShowMenu( station.Title, rows, station, business is null ? "" : OwnerLine( business ) );
	}

	static string OwnerLine( BusinessInfo business )
	{
		var data = Businesses.Data( business );
		return data.IsOwned ? $"{business.Name}, owned by {data.OwnerName}" : $"{business.Name}. The city is looking for an owner.";
	}

	/// <summary>A permission that counts off duty too, for things a boss does before opening up.</summary>
	bool Allows( JobInfo job, string permission ) => JobId == job.Id && job.Allows( permission, Rank );

	void TakeJob( string jobId )
	{
		SetJob( jobId );
		Notify( $"You now work as {Job.Name}", "work" );
		ToggleDuty();
	}

	// City Hall ---------------------------------------------------------------------------------------------------

	/// <summary>Server: the job center doesn't hand out jobs. It tells you where to go.</summary>
	public void OpenJobCenter( Station station )
	{
		var rows = new List<MenuOption>();

		foreach ( var job in Jobs.All.Where( x => x.Id != "civilian" ).OrderBy( x => x.Whitelisted ).ThenBy( x => x.Name ) )
		{
			var place = Businesses.Workplace( job.Id );
			if ( place is null ) continue;

			var how = job.Whitelisted ? "Apply there in person" : "Open to everyone. Sign on there";
			rows.Add( new MenuOption( job.Name, () =>
			{
				if ( _deliveryId is not null )
				{
					Notify( "Finish your delivery first", "error" );
					return;
				}

				SetObjective( $"{job.Name}: ask at {place.Title}", place.WorldPosition );
				Notify( "It's marked on your screen", "location_on" );
			}, $"{how}. {job.Description}", job.Icon ) );
		}

		rows.Add( new MenuOption( "Own a business", () => OpenOwnership( station ), "Put a plan to the city, and pay for it once it's approved", "storefront" ) );
		ShowMenu( station.Title, rows, station, "Where would you like to go?" );
	}

	void OpenOwnership( Station station )
	{
		var city = GameManager.Current.City;
		var rows = new List<MenuOption>();

		foreach ( var business in Businesses.All )
		{
			var data = Businesses.Data( business );
			var mine = city.Applications.FirstOrDefault( x => x.BusinessId == business.Id && x.CharacterId == CharacterId );

			if ( data.OwnerId == CharacterId )
				rows.Add( new MenuOption( $"{business.Name}: sell it back, ${business.Price / 2:n0}", () => SellBusiness( business, station ), "The city pays half. What's in the account goes to you.", "sell" ) );
			else if ( data.IsOwned )
				rows.Add( new MenuOption( business.Name, null, $"Owned by {data.OwnerName}", "storefront", true ) );
			else if ( mine is { Approved: true } )
				rows.Add( new MenuOption( $"{business.Name}: pay ${business.Price:n0}", () => BuyBusiness( business, mine.Id ), "Approved. It's yours once you've paid.", "verified" ) );
			else if ( mine is not null )
				rows.Add( new MenuOption( business.Name, null, "The city is looking at your plan", "hourglass_top", true ) );
			else
				rows.Add( new MenuOption( business.Name, () => AskAll( $"{business.Name}: your plan", OwnerQuestions, answers => SendApplication( null, business, OwnerQuestions, answers ), station ), $"${business.Price:n0}, if the city approves you", "storefront" ) );
		}

		if ( rows.Count == 0 ) return;
		ShowMenu( "Own a business", rows, station, "The city decides who gets a license. It only costs you once you're approved." );
	}

	static readonly List<string> OwnerQuestions = new()
	{
		"How would you run it?",
		"Who would work for you?",
		"Have you run anything before?"
	};

	static readonly List<string> JobQuestions = new()
	{
		"Why do you want to work here?",
		"What have you done before?",
		"When are you usually around?"
	};

	void BuyBusiness( BusinessInfo business, string applicationId )
	{
		var city = GameManager.Current.City;
		var application = city.Applications.FirstOrDefault( x => x.Id == applicationId && x.Approved && x.CharacterId == CharacterId );
		if ( application is null || Businesses.Data( business ).IsOwned ) return;

		if ( !Charge( business.Price ) )
		{
			Notify( $"It costs ${business.Price:n0}", "error" );
			return;
		}

		city.Applications.RemoveAll( x => x.BusinessId == business.Id );
		Businesses.SetOwner( business, this );
		SaveNow();
		Notify( $"{business.Name} is yours. Clock in at the counter to run it.", "storefront" );
	}

	void SellBusiness( BusinessInfo business, Station station )
	{
		Confirm( $"Sell {business.Name}?", "This can't be undone, and you'd have to be approved again to get it back.", () =>
		{
			var data = Businesses.Data( business );
			if ( data.OwnerId != CharacterId ) return;

			var pay = business.Price / 2 + data.Account;
			Businesses.Release( business );
			AddBank( pay );
			SaveNow();
			Notify( $"The city paid you ${pay:n0}", "payments" );
		}, station );
	}

	// Applications ------------------------------------------------------------------------------------------------

	static IEnumerable<JobApplication> Applications( string jobId ) => GameManager.Current.City.Applications.Where( x => x.JobId == jobId );

	/// <summary>Server: asks one question after another, then gives you all the answers.</summary>
	public void AskAll( string title, List<string> questions, Action<List<string>> done, Component near = null )
	{
		var answers = new List<string>();

		void Next()
		{
			if ( answers.Count >= questions.Count )
			{
				done( answers );
				return;
			}

			AskText( $"{title} ({answers.Count + 1} of {questions.Count})", "Your answer", answer =>
			{
				answers.Add( answer );
				Next();
			}, near, questions[answers.Count] );
		}

		Next();
	}

	void Apply( Station station, JobInfo job )
	{
		var questions = job.Questions.Count > 0 ? job.Questions : JobQuestions;
		AskAll( job.Name, questions, answers => SendApplication( job, null, questions, answers ), station );
	}

	void SendApplication( JobInfo job, BusinessInfo business, List<string> questions, List<string> answers )
	{
		if ( Data is null ) return;

		var city = GameManager.Current.City;
		var application = new JobApplication
		{
			CharacterId = CharacterId,
			Name = Data.FullName(),
			Phone = Data.Phone,
			Date = DateTime.Now.ToString( "MMM d" ),
			JobId = job?.Id ?? "",
			BusinessId = business?.Id ?? "",
			Questions = questions.ToList(),
			Answers = answers
		};

		// One at a time for each place
		if ( city.Applications.Any( x => x.CharacterId == CharacterId && x.JobId == application.JobId && x.BusinessId == application.BusinessId ) ) return;

		city.Applications.Add( application );
		Storage.SaveCity( city );
		Notify( "Your application is in. Keep your phone on you.", "mail" );

		if ( business is not null )
		{
			TellAdmins( $"{application.Name} wants to own {business.Name}. Type /applications to read it." );
			return;
		}

		var bosses = All.Where( x => x.Data is not null && x.Allows( job, Perm.Manage ) ).ToList();
		foreach ( var boss in bosses )
			boss.Notify( $"{application.Name} has applied for work", "inbox" );

		if ( bosses.Count == 0 )
			TellAdmins( $"{application.Name} applied as {job.Name}, and no boss is around. Type /applications to read it." );
	}

	static void TellAdmins( string text )
	{
		foreach ( var admin in All.Where( x => x.IsAdmin ) )
			admin.SendChat( "admin", "City", text );
	}

	void OpenApplications( Station station, JobInfo job )
	{
		if ( !Allows( job, Perm.Manage ) ) return;

		var rows = Applications( job.Id ).Select( x => new MenuOption( x.Name, () => ReadApplication( x, station ), $"Sent {x.Date}", "description" ) ).ToList();
		if ( rows.Count == 0 )
		{
			Notify( "Nobody's waiting", "inbox" );
			return;
		}

		ShowMenu( "Applications", rows, station );
	}

	/// <summary>Server: every application in the city, for admins.</summary>
	public void OpenAllApplications()
	{
		if ( !IsAdmin ) return;

		var rows = GameManager.Current.City.Applications.Where( x => !x.Approved )
			.OrderBy( x => x.BusinessId.Length == 0 )
			.Select( x => new MenuOption( x.Name, () => ReadApplication( x, null ), x.BusinessId.Length > 0 ? $"To own {Businesses.Get( x.BusinessId )?.Name}, sent {x.Date}" : $"To work as {Jobs.Get( x.JobId )?.Name}, sent {x.Date}", x.BusinessId.Length > 0 ? "storefront" : "description" ) )
			.ToList();

		if ( rows.Count == 0 )
		{
			Notify( "There are no applications", "inbox" );
			return;
		}

		ShowMenu( "Applications", rows );
	}

	/// <summary>Whether this person decides on an application: the boss for work, and admins for anything.</summary>
	bool Decides( JobApplication application )
	{
		if ( Data is null || !GameManager.Current.City.Applications.Contains( application ) ) return false;
		return IsAdmin || (application.BusinessId.Length == 0 && Jobs.Get( application.JobId ) is { } job && Allows( job, Perm.Manage ));
	}

	void ReadApplication( JobApplication application, Station station )
	{
		if ( !Decides( application ) ) return;

		var business = Businesses.Get( application.BusinessId );
		var text = string.Join( "\n\n", application.Questions.Zip( application.Answers, ( q, a ) => $"{q}\n{a}" ) );

		ShowMenu( application.Name, new[]
		{
			new MenuOption( "Call them in to talk", () =>
			{
				if ( !Decides( application ) ) return;
				Send( application, business is null ? $"About your application: come in and talk to us. {Data.FullName()}, {Data.Phone}" : $"The city wants to talk about your plan for {business.Name}." );
				AddContact( application.Name, application.Phone );
				Notify( $"You sent for them. Their number is {application.Phone}.", "sms" );
			}, application.Phone, "sms" ),

			new MenuOption( business is null ? "Hire" : "Approve", () =>
			{
				if ( !Decides( application ) ) return;

				if ( business is not null )
				{
					application.Approved = true;
					Send( application, $"The city approved your plan for {business.Name}. Come to City Hall with ${business.Price:n0}." );
				}
				else
				{
					GameManager.Current.City.Applications.Remove( application );
					Send( application, $"You're hired as {Jobs.Get( application.JobId )?.Name}. Come in to start.", application.JobId );
				}

				Storage.SaveCity( GameManager.Current.City );
				Notify( "They've been told", "check" );
			}, business is null ? "They can start as soon as they come in" : "They still have to pay for it", "check" ),

			new MenuOption( "Turn down", () =>
			{
				if ( !Decides( application ) ) return;

				GameManager.Current.City.Applications.Remove( application );
				Send( application, business is null ? $"Your application as {Jobs.Get( application.JobId )?.Name} was turned down." : $"The city turned down your plan for {business.Name}." );
				Notify( "They've been told", "close" );
			}, "", "close" )
		}, station, text );
	}

	/// <summary>Tells an applicant something, now or the next time they play.</summary>
	static void Send( JobApplication application, string text, string hiredFor = "" )
	{
		var them = All.FirstOrDefault( x => x.CharacterId == application.CharacterId && x.Data is not null );
		var letter = new Letter { CharacterId = application.CharacterId, Text = text, HiredFor = hiredFor };

		if ( them.IsValid() )
			them.ReadLetter( letter );
		else
			GameManager.Current.City.Letters.Add( letter );
	}

	void ReadLetter( Letter letter )
	{
		if ( letter.HiredFor.Length > 0 )
			Hire( letter.HiredFor );

		AddMessage( "City mail", letter.Text, mine: false );
		Notify( letter.Text, "mail" );
	}

	/// <summary>Server: catches them up on what happened while they weren't playing.</summary>
	void ReadLetters()
	{
		var city = GameManager.Current.City;

		foreach ( var letter in city.Letters.Where( x => x.CharacterId == CharacterId ).ToList() )
		{
			city.Letters.Remove( letter );
			ReadLetter( letter );
		}

		// Someone who lost their business while they were away isn't the owner any more
		foreach ( var business in Businesses.All )
		{
			var job = business.Job;
			if ( job is null || job.Ranks.Count < 2 || Businesses.Data( business ).OwnerId == CharacterId ) continue;

			if ( Data.Ranks.TryGetValue( job.Id, out var rank ) && rank >= business.OwnerRank && !IsAdmin )
				Fire( job.Id );
		}
	}
}
