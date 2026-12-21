using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace IndDictionary
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Flyout_Page : FlyoutPage
    {
        public bool Xmode=false;
        byte actPage = 0;
		//public bool Transl { set => transl = value; }
		public Flyout_Page()
        {
            InitializeComponent();

            //FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
            if (DeviceInfo.Current.Platform == DevicePlatform.WinUI)
                FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
            Detail = new NavigationPage(new WordPage(false));
        }
        protected void onPinClick(object sender, EventArgs e)
        {
            bool pin = FlyoutLayoutBehavior != FlyoutLayoutBehavior.Split;
            PinButton.Text = !pin ? "\U0001F4CC" : "\U0001F4CD";

            FlyoutLayoutBehavior = pin
                ? FlyoutLayoutBehavior.Split
                : FlyoutLayoutBehavior.Popover;

            if (!pin)
                IsPresented = false;
        }
        protected void onSelected(object sender, SelectedItemChangedEventArgs e)
        {
            switch (e.SelectedItemIndex)
            {
                case 0:
                    {
                        Detail = new NavigationPage(new WordPage(Xmode)); break;
                    }
                case 1:
                    {
                        Detail = new NavigationPage(new TestPage(Xmode)); break;
                    }
                case 2:
                    {
                        Detail = new NavigationPage(new Know_Dont(Xmode)); break;
                    }
                case 3:
                    {
                        Detail = new NavigationPage(new AccordancePage()); break;
                    }
                case 4:
                    {
                        Detail = new NavigationPage(new Yes_No_Page()); break;
                    }
                case 5:
                    {
                        Detail = new NavigationPage(new GatherWord()); break;
                    }
            }
            actPage = (byte)e.SelectedItemIndex;
            //Detail = new NavigationPage(new WordPage(transl));
            //IsPresented = false;
            if (FlyoutLayoutBehavior == FlyoutLayoutBehavior.Popover
        || DeviceInfo.Current.Idiom == DeviceIdiom.Phone)
                IsPresented = false;
        }
        protected void onModeChanged(object sender, EventArgs e)
        {
            Xmode = ModePicker.SelectedIndex==0? false: true;
            onSelected(this, new SelectedItemChangedEventArgs(Sections,actPage));
		}

	}

}