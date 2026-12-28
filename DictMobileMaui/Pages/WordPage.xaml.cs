

using DictMobile.Databases;
using DictMobile.models;
using DictMobile.ViewModels;
using DictMobileMaui.Auxilary;
using IndDictionary.Converters;
using Microsoft.Maui.Layouts;
using System.Collections.ObjectModel;

namespace IndDictionary
{
	//public enum bool {word, translation, none };
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class WordPage : ContentPage
	{
		dict focusedItem;
		bool side;
		bool _byDate;
		bool ignoreToggle = false;
		FullInform fullinform;
		bool _showSecondField = false;
		public bool showSecondField { get => _showSecondField;
            set
            {
                if (_showSecondField != value)
                {
                    _showSecondField = value;
                    OnPropertyChanged(nameof(showSecondField));
                }
            }
        }
		WhatToShow wts = WhatToShow.alltogether;
		ListView ListTable;
		//SearchBar searchBar;
        CancellationTokenSource _cts;
        ObservableCollection<dict> items;
		WordsViewModel wvm ;
		Grid cellLayout;
		protected void OnShowTranslation(object? Sender, EventArgs e)
		{
			showSecondField = !showSecondField;
			showSecond.Text=showSecondField?"W-T":"W";
		}
        protected async void OnSortDate(object? Sender, EventArgs e)
        {
			_byDate = true;
			SortDateButton.IsEnabled = false;
			SortNameButton.IsEnabled = true;
			await Sort();
        }
		protected async void OnSortName(object? Sender, EventArgs e)
		{
			_byDate = false;
            SortDateButton.IsEnabled = true;
			SortNameButton.IsEnabled = false;
            await Sort();
        } 
        public WordPage(bool _side)
		{
            var mainCol = new ColumnDefinition();
			mainCol.Width = new GridLength(1.5, GridUnitType.Star);
            
            InitializeComponent();
			side = _side;
            fullinform = new FullInform(false);
            ListTable = new ListView
			{
                //ItemsSource = Data(_side),
                HasUnevenRows = true,
                ItemTemplate = new DataTemplate(() =>
				{
					Label MainField = new Label
					{
						LineBreakMode = LineBreakMode.TailTruncation,
						FontSize = 16,
						Padding = new Thickness(10, 10, 0, 0)
                    };
					Binding bindVisible = new Binding(path: nameof(showSecondField), source: this);
					Label SecondField = new Label
					{
						LineBreakMode = LineBreakMode.TailTruncation,
						FontSize = 16,
						FontAttributes = FontAttributes.Italic,
						Padding = new Thickness(10,0,0,10)
					};

					if (_side)
					{
                        MainField.SetBinding(Label.TextProperty, "Translation");
						SecondField.SetBinding(Label.TextProperty, "Word");
                    }

					else
					{
                        MainField.SetBinding(Label.TextProperty, "Word");
                        SecondField.SetBinding(Label.TextProperty, "Translation");
                    }
                    SecondField.SetBinding(Label.IsVisibleProperty, bindVisible);
					
					ExtSwitch extswitch = new ExtSwitch();
					extswitch.Toggled += OnToggled!;
					extswitch.SetBinding(ExtSwitch.IDProperty, "id");
					extswitch.SetBinding(ExtSwitch.IsToggledProperty, "Usersel");

					GradeIndicator rateIndicator = new(6);
					Indicator relevationIndicator = new(7);
					rateIndicator.SetBinding(GradeIndicator.rateValueProperty, "Grade");
                    relevationIndicator.SetBinding(Indicator.rateValueProperty, "Relevation");
					
					VerticalStackLayout indicators = new()
					{
						VerticalOptions = LayoutOptions.Center,
						Children = {relevationIndicator, rateIndicator} 
                    };

					cellLayout = new Grid
					{
						ColumnDefinitions =
						{
							mainCol,
							//secondCol,
							new ColumnDefinition { Width = new GridLength(50, GridUnitType.Absolute)},   // Switch
							new ColumnDefinition { Width = new GridLength(0.2, GridUnitType.Star) },   // Indicators
							new ColumnDefinition { Width = GridLength.Auto },   // Edge

                        }
					};
                    cellLayout.Add(MainField, 0, 0);
                    cellLayout.Add(SecondField, 0, 1);
                    cellLayout.Add(extswitch, 1, 0);
					cellLayout.SetRowSpan(extswitch, 2);
					cellLayout.Add(indicators, 2, 0);
					cellLayout.SetRowSpan(indicators, 2);
 
                    return new ViewCell { View = cellLayout };
                }
				)
			};
            NavigationButtons navButtons = new NavigationButtons(this);
			
			ListTable.ItemTapped += OnPress;
			//MainStack.Add(searchBar, 0, 0);
			MainStack.Add(ListTable, 0, 1);
			MainStack.Add(navButtons, 0, 2);
            string visualState = DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Landscape ? "Landscape" : "Portrait";
            VisualStateManager.GoToState(MainStack, visualState);
        }
        private void OnMainDisplayInfoChanged(object sender, DisplayInfoChangedEventArgs e)
        {
            string visualState = DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Landscape ? "Landscape" : "Portrait";
            VisualStateManager.GoToState(MainStack, visualState);
        }
        public void PassParams(WhatToShow _wts)
		{
			wts=_wts;
			//ListTable.ItemsSource = App.Database.showTableDict(_showAll, _wts);
		}
		protected async void OnPress(object? sender, ItemTappedEventArgs e)
		{
			focusedItem = (dict)e.Item;
			//fullinform = new FullInform(false);
			//lt.GetTopicList();
            fullinform.BindingContext = focusedItem;
			await Navigation.PushAsync(fullinform);
		}
		protected void OnToggled(object sender, ToggledEventArgs e)
		{
			if (ignoreToggle) return;
			focusedItem = App.Database.findOneRecord((sender as ExtSwitch)!.ID)!;
			if (focusedItem == null) return;
			if (focusedItem.Usersel == e.Value) return;
			{
				focusedItem.Usersel = e.Value;
				App.Database.saveRecD(focusedItem, true);
			}
		}
		protected async void OnAddPressed(object sender, EventArgs e)
		{
			FullInform fullinform = new FullInform(true);
			await Navigation.PushAsync(fullinform);
		}
        protected async void OfflineSearch(object sender, EventArgs e)
        {
			var result = App.offliner.findRussian(searchBar.Text);
			if (result.Count == 0)
				result = App.offliner.findEnglish(searchBar.Text);
			ListTable.ItemsSource = result;

        }

        protected async void Searching(Object sender, TextChangedEventArgs e)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            try
            {
                await Task.Delay(300, token); // debounce
                //var text = e.NewTextValue;
		await wvm.Search(e.NewTextValue);
				await Sort();
                
            }
            catch (TaskCanceledException) { }
        }

		private async Task Sort()
		{
            var result = wvm.WordsList;
			List<dict> sorted;
			if (!_byDate)
				sorted = side
					? result.OrderBy(f => f.Translation).ToList()
					: result.OrderBy(f => f.Word).ToList();
			else
				sorted = result.OrderByDescending(f => f.DateRec).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                items = new ObservableCollection<dict>(sorted);
                ListTable.ItemsSource = items;
            });
        }

        protected async override void OnAppearing()
        { 
			base.OnAppearing();
			wvm = new(((App)Microsoft.Maui.Controls.Application.Current).ShowAll, wts, side);
			AddButton.IconImageSource = ImageHelper.Recolor("add1.png", App.Current!.Resources["NavigationTextColor"] as Color);
			SortNameButton.IconImageSource = ImageHelper.Recolor("alphabet.png", App.Current!.Resources["NavigationTextColor"] as Color);
            SortDateButton.IconImageSource = ImageHelper.Recolor("date.png", App.Current!.Resources["NavigationTextColor"] as Color);
            if (searchBar.Text!=null)
				await wvm.Search(searchBar.Text);
			else
				await wvm.LoadAsync();
			ignoreToggle = true;
			ListTable.ItemsSource = wvm.WordsList;
			await Task.Delay(50);
			ignoreToggle = false;
			
			//earlyopen = true;
        }
        protected override void OnDisappearing()
        {
			ignoreToggle = true;
			base.OnDisappearing();

        }
    }
}