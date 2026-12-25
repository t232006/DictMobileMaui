
//using //Android.Content.Res;
using DictMobile.addition;
using DictMobile.models;
using DictMobile.ViewModels;
using IndDictionary.addition;
using System.Collections.ObjectModel;

namespace IndDictionary
{
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class FullInform : ContentPage
	{
		dict TempDict, OldDict;
		bool blank;
		//bool editable = false;
		ObservableCollection<dict> found;
		IEnumerable<topic> TempTop;
		ToolbarItem ConfirmItem;
		ToolbarItem CancelItem;
		ToolbarItem DeleteItem;
		ToolbarItem EditItem;

		public FullInform(bool _blank)
		{
			InitializeComponent();
			blank = _blank;
			EditBox.IsToggled=blank;
			ConfirmItem = new ToolbarItem()
			{
				//Text = "Confirm",
				Order = ToolbarItemOrder.Primary,
				Priority = 0,
				IconImageSource = "ok.png"
			};
			CancelItem = new ToolbarItem()
			{
				//Text = "Cancel",
				Order = ToolbarItemOrder.Primary,
				Priority = 1,
				IconImageSource = "cancel.png"
			};
			DeleteItem = new ToolbarItem()
			{
				//Text = "Delete",
				Order = ToolbarItemOrder.Primary,
				Priority = 2,
				IconImageSource = "trash_bin_small.png"
			};
			EditItem = new ToolbarItem()
			{
				//Text = "Edit",
				Order = ToolbarItemOrder.Primary,
				Priority = 3,
				IconImageSource = "edit1.png"
			};
			
			ConfirmItem.Clicked += onConfPress!;
			CancelItem.Clicked += onDeclPress!;
			DeleteItem.Clicked += onDelPress!;
			EditItem.Clicked += onEditBut!;
			if (_blank)
			{
				ToolbarItems.Add(ConfirmItem);
				ToolbarItems.Add(CancelItem);
				ToolbarItems.Add(DeleteItem);
			}
			else ToolbarItems.Add(EditItem);
            DeviceDisplay.Current.MainDisplayInfoChanged += OnMainDisplayInfoChanged;
			string visualState = "Portrait";
#if ANDROID
            visualState = DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Landscape ? "Landscape" : "Portrait";
#endif
            VisualStateManager.GoToState(ContentSpace, visualState);
        }
        private void OnMainDisplayInfoChanged(object sender, DisplayInfoChangedEventArgs e)
		{
			string visualState = DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Landscape ? "Landscape" : "Portrait";
			VisualStateManager.GoToState(ContentSpace, visualState);
		}



        protected void onEditBut(object sender, EventArgs e)
		{
			EditBox.IsToggled = !EditBox.IsToggled;
			
			OldDict = (dict)TempDict.Clone();
		}
		protected void onEditBoxToggle(object sender, EventArgs e)
		{
            if (EditBox.IsToggled)
            {
                //(sender as ToolbarItem).;
				if (!blank)
				{
					ToolbarItems.Add(DeleteItem); ToolbarItems.Add(ConfirmItem); ToolbarItems.Add(CancelItem);
					//TopicSpace.SelectedItem = App.TopicsViewModel.TopicsList.IndexOf(TopicSpaceLabel.Text);
				}
                
            }
            else
            {
                //(sender as Button).BackgroundColor = Color.Gainsboro;
                ToolbarItems.Remove(DeleteItem); ToolbarItems.Remove(ConfirmItem); ToolbarItems.Remove(CancelItem);
            }
        }
		protected void onTextChanged(object Sender, TextChangedEventArgs e)
		{
			(Sender as Editor).Text = serbian_letters_exchange.MakeSerbian(e.NewTextValue);
		}

		async protected void onConfPress(object Sender, EventArgs e)
		{
			if (TopicSpace.SelectedItem != null)
			{
                //ObservableCollection<dict> found;
				
                if (blank)
				{
					found = await App.Database.findRecordsAsync(TempDict.Word, f => f.Word);
					if (found.Any())
					{
						bool result=await DisplayAlert($"Phrase '{TempDict.Word}' already presents in dictionary as part of {found[0].Word}", "Add anyway?", "Yes", "Cancel");
						if (!result) return; 
					}
					found = await App.Database.findRecordsAsync(TempDict.Translation, f => f.Translation);
					if (found.Any())
					{
						bool result = await DisplayAlert($"Phrase '{TempDict.Translation}' already presents in dictionary as part of {found[0].Translation}", "Add anyway?", "Yes", "Cancel");
						if (!result) return; 
					}
                }
				TempDict = App.Database.findOneRecord(App.Database.saveRecD(TempDict, OldDict, TopicSpace.SelectedItem.ToString()!))!; 
			}
			try {await Navigation.PopAsync(); } catch (Exception ex) { await DisplayAlert(ex.Message, "Error",  "OK"); }
			

		}

		protected void onDeclPress(object Sender, EventArgs e)
		{
            EditBox.IsToggled = false;
            Navigation.PopAsync();
		}

		protected void onDelPress(object Sender, EventArgs e)
		{
            EditBox.IsToggled = false;
            App.Database.deleteRecD((this.BindingContext as dict).id);
			Navigation.PopAsync();
		}

		protected override async void OnAppearing()
		{

            //TopicSpace.ItemsSource = TempTop.Select(p => p.Name).ToList();
            ConfirmItem.IconImageSource = ImageHelper.Recolor("ok.png", App.Current!.Resources["NavigationTextColor"] as Color);
            DeleteItem.IconImageSource = ImageHelper.Recolor("trash_bin_small.png", App.Current!.Resources["NavigationTextColor"] as Color);
            CancelItem.IconImageSource = ImageHelper.Recolor("cancel.png", App.Current!.Resources["NavigationTextColor"] as Color);
            EditItem.IconImageSource = ImageHelper.Recolor("edit1.png", App.Current!.Resources["NavigationTextColor"] as Color);
            if (!blank)
			{
                TempTop = App.Database.showTableTopic();
                TempDict = this.BindingContext as dict;

				App.TopicsViewModel.CurrentDict = TempDict!;
				
				found = await App.Database.findRecordsAsync(TempDict.Word, f => f.Word);
				if (found.Any())		//if 
				{
                    TempDict!.Relevation++;
					App.Database.saveRecD(TempDict, false);	
                }
			}
			else
			{
				TempDict = new dict();
				this.BindingContext = TempDict;
				
			}
			//ConfirmB.IsVisible = blank;			
			base.OnAppearing();
		}
		protected override void OnDisappearing()
		{
			if (EditBox.IsToggled)
			{
				if (TempDict.Relevation > 0)
				{
					TempDict!.Relevation--;  //editing to not account as relevaton
					App.Database.saveRecD(TempDict, false);
				}
					
				onEditBut(this, new EventArgs()); //close tools buttons
			}
			base.OnDisappearing();
		}
	}
}