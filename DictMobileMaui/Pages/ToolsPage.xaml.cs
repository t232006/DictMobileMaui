using DictMobile.Databases;
using DictMobile.models;
using IndDictionary.addition;
using IndDictionary.Pages;
using System.Collections.ObjectModel;

namespace IndDictionary
{
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class ToolsPage : ContentPage
	{
		//bool showAll = true;
		WhatToShow wts = WhatToShow.alltogether;
		WordPage detail;
		public ToolsPage(WordPage Detail)
		{
			InitializeComponent();
			//if (Detail.transl) Title = "Translation"; else Title = "Word";
			
			detail = Detail;
			NavigationButtons navButtons = new NavigationButtons(Detail);
			forNavButtons.Children.Add(navButtons);
		}
		protected override void OnDisappearing()
		{
			detail.PassParams(wts);
			base.OnDisappearing();
		}

		protected void onToCopySelected(object Sender, EventArgs e)
		{
			GoButton.IsVisible = true;
		}
		protected void onGoPress(object Sender, EventArgs e)
		{
			GoButton.IsVisible = false;
			App.Database.doSelectedToTopic(CopyToTopic.SelectedItem.ToString());
		}
		
		protected override void OnAppearing()
		{
			ShowSelected.IsChecked = App.Database.AnySelection(wts);
            DateLabel.Text = "Last record: " + App.Database.getInfo(2);
			CountLabel.Text = "Records count: " + App.Database.getInfo(1);
			SelectCountLabel.Text = "Selected count: " + App.Database.getInfo(3);
			CopyToTopic.ItemsSource = App.Database.showTableTopic().Select(n=>n.Name).ToList();

			base.OnAppearing();
		}
		protected void OnAll(object sender, EventArgs e)
		{
			wts = WhatToShow.alltogether;
            
        }
		protected void OnPhrases(object sender, EventArgs e)
		{
			wts = WhatToShow.phrases;

        }
		protected void OnWords(object sender, EventArgs e)
		{
			wts = WhatToShow.words;

		}
		protected async void onReset(object sender, EventArgs e)
		{
			App.Database.ResetSelection(); App.Database.ResetSelection(); //double reset. Unknown error!
            await DisplayAlert("Confirmation", "Selection has been droped", "OK");
            ShowSelected.IsChecked = App.Database.AnySelection(wts);
        }
        protected async void onResetRating(object sender, EventArgs e)
        {
            App.Database.ResetRating();
			await DisplayAlert("Confirmation", "Rating has been droped", "OK");
        }

		async Task<FileResult> PickAndShow(PickOptions options)
		{
			var result = await FilePicker.PickAsync(options);
			if (result != null)
			{
				if (result.FileName.EndsWith("db", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						using (var readStream = await result.OpenReadAsync())
						{
							string st = Path.Combine(App.APPFOLDER, result.FileName);
							if (File.Exists(st))
							{
								byte adder = 1;
								do
								{
									string? fpath = Path.GetDirectoryName(st);
									string fname = $"{Path.GetFileNameWithoutExtension(st)}_{adder++}.db";
									st = Path.Combine(fpath!, fname);
								} while (File.Exists(st));
							}
								
							using (var fileStream = new FileStream(st, FileMode.Create, FileAccess.Write))
							{
								await readStream.CopyToAsync(fileStream);
							}
							Preferences.Remove("current");
							//App.Current.Properties.Add("current", st);
							Preferences.Set("current", st);
							App.databasename = result.FileName;
							App.Database.toReboot = true;
							App.Database.ResetSelection();
							App.TopicsViewModel.GetTopicList();
						}
					}
					catch { }
					;
				}
			}
			return result!;

		}
		protected void onStartSynchr(object sender, CheckedChangedEventArgs e)
		{
			Preferences.Set("DoSynchronization", DoSynchronization.IsChecked);
		}
		protected async void onPostSync(object sender, EventArgs e)
		{
            App.Database.LastPostUpdate = Preferences.Get($"LastPostUpdateTime{App.Database.BDID}", DateTime.Now);
            httpResponce ps=await App.PostAsync();
			if (ps.success)
            {
				await DisplayAlert("Sending", $"Topics sent: {ps.topicCount};\nRecords sent: {ps.dictCount}", "OK");
                //App.Database.LastPostUpdate = DateTime.Now;
                //	Preferences.Set("LastPostUpdateTime", DateTime.Now);
            }
        }
		
		protected async void onGetSync(object sender, EventArgs e)
		{
			void forProgressBar(uint progress)
			{
				uint progressSpread = progress >> 16;
				uint iternumber = progress & 0XFFFF;
				CloudProgress.Progress = (double) iternumber / progressSpread;
			}
			App.onIter += forProgressBar;
			try
			{

				CloudProgress.IsVisible = true;
				httpResponce hr;
				hr = await App.GetAsync();
				if (hr.success)
				{
					if ((hr.topicCount != null) || (hr.dictCount != 0))
						await DisplayAlert("Receiving", $"Topics received: {hr.topicCount};\nRecords received: {hr.dictCount}", "OK");
				}
			}
			finally
			{
				CloudProgress.IsVisible = false;
				App.onIter -= forProgressBar;

			}

        }
		protected async void SaveToCloud(object sender, EventArgs e)
		{
            string currentDB = Preferences.Get("current", "");
			string DBName = Path.GetFileName(currentDB);
			string? DBPath = Path.GetDirectoryName(currentDB);
			App.Database.dispose();
			try
			{
				string mes = await SyncCloud.SaveToCloud(App.SECRETFILE, DBPath!, DBName);
				if (mes == DBName)
					await DisplayAlert("Copied", $"Dictionary {DBName} has been saved", "OK");
				else
					await DisplayAlert("Error", mes, "OK");

            }
			catch (Exception Ex)
			{
				await DisplayAlert("Error!", Ex.Message, "OK");
			}
			App.Database.toReboot = true; 
		}

		protected void onNewDict(object sender, EventArgs e)
		{
			//string destination = Path.GetDirectoryName(App.databasename)!;
			string filename = App.DEFAULTDATABASENAME;
			string folder = App.APPFOLDER;
			string destination = Path.Combine(folder, filename);
			byte adder = 1;

			while (File.Exists(destination))
                {
                    destination = Path.Combine(folder,String.Concat(Path.GetFileNameWithoutExtension(filename),Convert.ToString(adder++),Path.GetExtension(filename)));

                } 
            App.CopyFilesFromResource(destination, App.DEFAULTDATABASENAME);
            App.LoadDBFirstTime(destination);
			App.TopicsViewModel.GetTopicList();
        }
		protected async void OnSynchr(object sender, EventArgs e)
		{
			var options = new PickOptions
			{
				FileTypes = new FilePickerFileType
				(new Dictionary<DevicePlatform, IEnumerable<string>>
				{
                    { DevicePlatform.Android, new[] { "application/x-sqlite3", "application/vnd.sqlite3", "application/octet-stream" } },
                    { DevicePlatform.WinUI, new[] { ".db" } }
				}),
				PickerTitle = "Please, select database file"
			};
			var result = await PickAndShow(options);
			if (result!=null)
				await DisplayAlert("Success!", "Dictionary has been copied from cloud", "OK");
			OnAppearing();

		}
		protected async void OpenLibrary(object sender, EventArgs e)
		{
			await Navigation.PushAsync(new FilesList());
		}
		private ObservableCollection<DateOrTopicClassAux> Container(bool Dates)
		{
            ObservableCollection<DateOrTopicClassAux> container = new ObservableCollection<DateOrTopicClassAux>();
            //IEnumerable<dict> tempcont = App.Database.showTopicsDates<dict>();
            IEnumerable<DateOrTopicClassAux> tempcont = App.Database.showTopicsDates(Dates);
            foreach (DateOrTopicClassAux t in tempcont)
            {
                container.Add(new DateOrTopicClassAux { DaOrTo = t.DaOrTo, Spoted = false, Amount = t.Amount });
            }
			return container;
        }
		protected async void onDates(object sender, EventArgs e)
		{   
			DateTopicForm dateForm = new DateTopicForm(Container(true), WhatToSelect.dates);
			await Navigation.PushAsync(dateForm);
		}

		protected async void onTopics(object sender, EventArgs e)
		{
			DateTopicForm topicForm = new DateTopicForm(Container(false), WhatToSelect.topics);
			await Navigation.PushAsync(topicForm);
		}
		
	}
}
