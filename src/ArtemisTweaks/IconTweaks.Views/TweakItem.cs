using System;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Media;
using IconTweaks.Core;

namespace IconTweaks.Views;

public sealed class TweakItem : ObservableObject
{
	private bool _isOn;

	private bool _busy;

	private string? _unavailable;

	private string? _status;

	public bool IsLocked => !AccountService.CanUse(Model);

	public bool LocksToUltimate => AccountService.RequiredTier(Model).Rank() >= AccountTier.Ultimate.Rank();

	public string LockBadge
	{
		get
		{
			if (AccountService.IsOff(Model))
			{
				return "PAUSED";
			}
			if (!LocksToUltimate)
			{
				return "PRO";
			}
			return "ULTIMATE";
		}
	}

	public string LockTip
	{
		get
		{
			if (AccountService.IsOff(Model))
			{
				return "Turned off by the Artemis Tweaks team for now";
			}
			if (!LocksToUltimate)
			{
				return "In Artemis Tweaks Premium";
			}
			return "In Artemis Tweaks Ultimate";
		}
	}

	public bool IsDevPreview => Model.DevPreview;

	public bool IsHidden
	{
		get
		{
			if (Model.DevPreview && !_isOn)
			{
				return !AccountService.IsUnlocked(AccountTier.Developer);
			}
			return false;
		}
	}

	public bool ShowTech
	{
		get
		{
			if (SettingsStore.Default.Current.Dev.ShowTechInfo)
			{
				return AccountService.IsUnlocked(Feature.TestFeatures);
			}
			return false;
		}
	}

	public string TechInfo => $"{Model.Id}  ·  {Model.Category}  ·  risk {Model.Risk}  ·  impact {Model.Impact}{(Model.NeedsAdmin ? "  ·  admin" : "")}{((Model.MinBuild > 0) ? $"  ·  build {Model.MinBuild}+" : "")}";

	public Tweak Model { get; }

	public string Title => Model.Title;

	public string Description => Model.Description;

	public string Glyph => Model.Glyph;

	public string CategoryTitle => TweakCatalog.CategoryTitle(Model.Category);

	public bool Recommended => Model.Recommended;

	public bool NeedsRestart => Model.NeedsRestart;

	public bool NeedsAdminWarning
	{
		get
		{
			if (Model.NeedsAdmin && !Admin.IsElevated)
			{
				return IsAvailable;
			}
			return false;
		}
	}

	public bool IsAvailable => _unavailable == null;

	public string? UnavailableReason => _unavailable;

	public string? StatusText => _status;

	public bool HasStatus => _status != null;

	public bool CanToggle
	{
		get
		{
			if (!_busy && IsAvailable && (!Model.NeedsAdmin || Admin.IsElevated))
			{
				if (IsLocked)
				{
					return _isOn;
				}
				return true;
			}
			return false;
		}
	}

	public bool IsBusy => _busy;

	public bool HasBackup => BackupStore.Default.Has(Model.Id);

	public bool IsAdvanced => Model.Risk == TweakRisk.Advanced;

	public bool HasRiskBadge => Model.Risk != TweakRisk.Safe;

	public string RiskText
	{
		get
		{
			if (Model.Risk != TweakRisk.Advanced)
			{
				return "Use with care";
			}
			return "Advanced";
		}
	}

	public Brush RiskBrush => Ui.Brush((Model.Risk == TweakRisk.Advanced) ? "DangerBrush" : "WarnBrush");

	public Brush RiskTint => Ui.Brush((Model.Risk == TweakRisk.Advanced) ? "DangerTintBrush" : "WarnTintBrush");

	public string ImpactText => Model.Impact switch
	{
		TweakImpact.High => "High impact", 
		TweakImpact.Medium => "Medium impact", 
		_ => "Low impact", 
	};

	public Brush ImpactBrush => Ui.Brush(Model.Impact switch
	{
		TweakImpact.High => "AccentBrush", 
		TweakImpact.Medium => "AccentSoftBrush", 
		_ => "SubTextBrush", 
	});

	public Brush ImpactTint => Ui.Brush((Model.Impact == TweakImpact.Low) ? "RaisedBrush" : "AccentTintBrush");

	public bool IsOn
	{
		get
		{
			return _isOn;
		}
		set
		{
			if (value != _isOn && !_busy)
			{
				ChangeAsync(value);
			}
		}
	}

	public TweakItem(Tweak model)
	{
		Model = model;
		SettingsStore.Default.Changed += () =>
		{
			Raise("ShowTech");
		};
		AccountService.Changed += () =>
		{
			Raise("IsLocked");
			Raise("IsHidden");
			Raise("CanToggle");
		};
		Themes.Changed += () =>
		{
			Raise("ImpactBrush");
			Raise("ImpactTint");
		};
	}

	public async Task<string?> ChangeAsync(bool on, bool showErrors = true, bool confirm = true)
	{
		if (on && IsLocked)
		{
			Raise("IsOn");
			if (showErrors)
			{
				string title = Title;
				string text;
				if (Model.DevPreview)
				{
					text = "\" is a developer preview.";
				}
				else
				{
					text = (AccountService.IsOff(Model) ? "\" is turned off by the Artemis Tweaks team for now." : (LocksToUltimate ? "\" is in Artemis Tweaks Ultimate." : "\" is in Artemis Tweaks Premium."));
				}
				Ui.Toast("\"" + title + text);
			}
			string result;
			if (Model.DevPreview)
			{
				result = "Developer preview";
			}
			else
			{
				result = (AccountService.IsOff(Model) ? "Turned off for now" : (LocksToUltimate ? "Ultimate only" : "Premium only"));
			}
			return result;
		}
		if ((on & confirm) && Model.Risk != TweakRisk.Safe && SettingsStore.Default.Current.ConfirmRiskyTweaks)
		{
			string text2 = ((Model.Risk == TweakRisk.Advanced) ? "This is an advanced tweak: it helps some PCs and makes things worse on others." : "This one has a trade-off, explained above.");
			if (!(await Ui.ConfirmAsync("Turn on \"" + Title + "\"?", Description + "\n\n" + text2 + " You can turn it off again at any time.", "Turn on")))
			{
				Raise("IsOn");
				return "Cancelled";
			}
		}
		SetBusy(busy: true);
		_isOn = on;
		Raise("IsOn");
		string error = null;
		try
		{
			_ = 1;
			try
			{
				await Task.Run(() =>
				{
					if (on)
					{
						Model.Apply(BackupStore.Default);
					}
					else
					{
						Model.TurnOff(BackupStore.Default);
					}
				});
				if (Model.NeedsRestart)
				{
					AppState.Instance.FlagRestart(Model.RestartNote);
				}
				ActivityLog.Default.Add(on ? "Turned on" : "Turned off", Title, ok: true);
			}
			catch (Exception ex)
			{
				error = Friendly(ex);
				ActivityLog.Default.Add(on ? "Couldn't turn on" : "Couldn't turn off", Title + ": " + error, ok: false);
				if (showErrors)
				{
					Ui.Toast("Couldn't change \"" + Title + "\": " + error, ToastKind.Error);
				}
			}
		}
		finally
		{
			await RefreshAsync();
			SetBusy(busy: false);
		}
		if (((error == null) & showErrors) && on != _isOn)
		{
			Ui.Toast("\"" + Title + "\" didn't stick. Something on your PC (like a work or school policy) may be overriding it.", ToastKind.Error);
		}
		return error;
	}

	public async Task<string?> UndoAsync()
	{
		SetBusy(busy: true);
		string error = null;
		try
		{
			await Task.Run(() =>
			{
				Model.Undo(BackupStore.Default);
			});
			if (Model.NeedsRestart)
			{
				AppState.Instance.FlagRestart(Model.RestartNote);
			}
			ActivityLog.Default.Add("Undid", Title, ok: true);
		}
		catch (Exception ex)
		{
			error = Friendly(ex);
			ActivityLog.Default.Add("Couldn't undo", Title + ": " + error, ok: false);
		}
		finally
		{
			await RefreshAsync();
			SetBusy(busy: false);
		}
		return error;
	}

	public async Task RefreshAsync()
	{
		(bool, string, string) tuple = await Task.Run(() =>
		{
			string text;
			try
			{
				text = Model.Unavailable();
			}
			catch
			{
				text = null;
			}
			bool item4;
			try
			{
				item4 = text == null && Model.IsApplied();
			}
			catch
			{
				item4 = false;
			}
			string item5;
			try
			{
				item5 = ((text == null) ? Model.Status() : null);
			}
			catch
			{
				item5 = null;
			}
			return (applied: item4, why: text, st: item5);
		});
		bool item = tuple.Item1;
		string item2 = tuple.Item2;
		string item3 = tuple.Item3;
		_isOn = item;
		_unavailable = item2;
		_status = item3;
		Raise("IsOn");
		Raise("HasBackup");
		Raise("IsAvailable");
		Raise("UnavailableReason");
		Raise("StatusText");
		Raise("HasStatus");
		Raise("CanToggle");
		Raise("NeedsAdminWarning");
	}

	private void SetBusy(bool busy)
	{
		_busy = busy;
		Raise("IsBusy");
		Raise("CanToggle");
	}

	public static string Friendly(Exception ex)
	{
		if (ex is UnauthorizedAccessException || ex is SecurityException)
		{
			if (!Admin.IsElevated)
			{
				return "Windows blocked the change. Run Artemis Tweaks as administrator.";
			}
			return "Windows is protecting this setting. It's locked by a Windows policy or managed by your organization, so even an administrator can't change it here.";
		}
		return ex.Message;
	}
}
