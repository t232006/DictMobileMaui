using DictMobile.Databases;
using DictMobile.httpMethods;
using DictMobile.models;
using DictMobile.Pages;
using DictMobile.ViewModels;
using IndDictionary.addition;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using Color = Microsoft.Maui.Graphics.Color;

//using Color = System.Drawing.Color;
using Path = System.IO.Path;

[assembly: XamlCompilation(XamlCompilationOptions.Compile)]
namespace IndDictionary
{
    public struct httpResponce
    {
        public bool success;
        public int? topicCount;
        public int? dictCount;
        public string? message;
        public httpResponce()
        {
            success = false; topicCount = null; dictCount = null; message = "";
        }

    }
    public partial class App : Application
    {
        public static string databasename;//!!reset after development
        public const string DEFAULTDATABASENAME = "dictionary_empty.db";    //only for default!
        public const string OFFLINEDICT = "offlineDict/OfflineDict.db";
        public static string APPFOLDER = FileSystem.AppDataDirectory;
        public static readonly string SECRETFILE = DeviceInfo.Platform == DevicePlatform.Android ?
                                                        "client_secret_mobile.json" :
                                                        "client_secret.json";

        static baseManipulation database;
        public static Offliner offliner;
        private static ListTopicsViewModel topicsViewModel;
        private static WordsViewModel wordsViewModel;
        public static readonly BindableProperty StartSynchrProperty =
            BindableProperty.Create(nameof(StartSynchr),
                typeof(bool),
                typeof(App), true);

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(MainPage)
            {
                Title = "DictMobile"
            };
        }

        public bool StartSynchr
        {
            get => (bool)GetValue(StartSynchrProperty);
            set => SetValue(StartSynchrProperty, value);
        }
        public static readonly BindableProperty ShowAllProperty =
            BindableProperty.Create(nameof(ShowAll),
                typeof(bool),
                typeof(App), true);

        public bool ShowAll
        {
            get => (bool)GetValue(ShowAllProperty);
            set => SetValue(ShowAllProperty, value);
        }

        public static ListTopicsViewModel TopicsViewModel
        {
            get
            {
                topicsViewModel ??= new ListTopicsViewModel();
                return topicsViewModel;
            }
        }
        public static WordsViewModel WordsViewModel
        {
            get
            {
                wordsViewModel ??= new WordsViewModel(true, WhatToShow.alltogether, true);
                return wordsViewModel;
            }
        }
        public static double screenWidth => DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density;
        public static double screenHeight => DeviceDisplay.MainDisplayInfo.Height / DeviceDisplay.MainDisplayInfo.Density;
        private static void SetDatabasename()
        {
            //Preferences.Clear();
            if (Preferences.ContainsKey("current"))
                databasename = Preferences.Get("current", "");
            else
            {
                databasename = Path.Combine(APPFOLDER, DEFAULTDATABASENAME);
                Preferences.Set("current", databasename);
            }
        }

        public static void CopyFilesFromResource(string filenameFull, string resFile)
        {
            if (!File.Exists(filenameFull))
            {
                //string filename = Path.GetFileName(filenameFull);
                using (Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"DictMobile.Resources.Raw.{resFile}"))
                {
                    using (FileStream dest = new FileStream(filenameFull, FileMode.OpenOrCreate))
                    {
                        s?.CopyTo(dest);
                        dest.Flush();
                    }
                }
            }
        }

        public static void LoadDBFirstTime(string dbPath)
        {
            
            if (database != null) database.dispose();
            database = new baseManipulation(dbPath);

            string baseInfo = $"{database.getInfo(1)}.{database.getInfo(2)}";
            Preferences.Set(databasename, baseInfo);

            Color BackColor = Color.FromArgb($"#{database.BDID:X6}");
            Current!.Resources["NavigationBarColor"] = BackColor;
            Current!.Resources["NavigationTextColor"] = BackColor.GetLuminosity() > 0.5? Colors.Black: Colors.White; //BlackWhite(BackColor); 
            //database.LastGetUpdate = database.LastRecordTimeForUpdate; //I dont know is it appropriate do it here or in the property directly
            //Preferences.Set($"LastGetUpdateTime{database.BDID}", database.LastRecordTimeForUpdate);

        }
        public static baseManipulation Database
        {
            get
            {
                if ((database == null) || (database.toReboot))
                { 
                    if (database != null) SetDatabasename();
                    string dbPath = databasename;
                    CopyFilesFromResource(dbPath, DEFAULTDATABASENAME);
                    LoadDBFirstTime(dbPath);                       
                } 
                return database!;
            }
        }
        public static async Task<httpResponce> PostAsync()
        {
            static async Task WriteLogAsync(string record)
            {
                StreamWriter sw;
                Debug.WriteLine(record);
                try
                {
                    using (sw = new(Path.Combine(APPFOLDER, "log.txt"), true))
                    {
                        await sw.WriteLineAsync(record);
                    }
                }
                catch (Exception e)
                {
                    Debug.WriteLine($"File error {e.Message}");
                }
                
                
            }
            HttpMethods httpMet = new HttpMethods();
            httpResponce result = new(); httpResponce res = new();
            
            try
            {
                res = await httpMet.PostTopicAsync(database.ListTopicToPost());
                if (!res.success) throw new Exception(res.message);
                result.topicCount = res.topicCount;
                string record = $"====> Topics {result.topicCount} Time: {database.LastPostUpdate}";
                await WriteLogAsync(record);

                res = await httpMet.PostDictAsync(database.ListDictToPost());
                if (!res.success) throw new Exception(res.message);
                result.dictCount = res.dictCount;
                record = $"====> Records {result.dictCount} Time: {database.LastPostUpdate}";
                await WriteLogAsync(record);

                result.success = true;

                database.LastPostUpdate = DateTime.Now;
                Preferences.Set($"LastPostUpdateTime{database.BDID}", database.LastPostUpdate);
                return result;
            }
            catch (Exception ex)
            {
                await WriteLogAsync($"error ====>, {ex.Message}");
                return result;
            }
        }
        public static event Action<uint>? onIter;
        public static async Task<httpResponce> GetAsync()
        {
            //uint progress;
            void _onIter(uint _progress)
            {
                onIter?.Invoke(_progress);
            }
            database.onIteration += _onIter;
            HttpMethods httpMet = new HttpMethods();
            httpResponce result = new();
            try
            {
                DateTime LocalLastGetUpdate = database.LastGetUpdate;
                uint? num = database.showTableTopic().First().DBID;
                List<topic>? t = await httpMet.GetListAsync<topic>(num, datesCorrection.toCorrectDate(LocalLastGetUpdate.ToString()));
                if (t != null)
                {
                    database.WriteTopicFromServer(t);
                    result.topicCount = t.Count;
                    Debug.WriteLine($"---->Received topics {t.Count} Time: {LocalLastGetUpdate}");
                }

                else return result;


                List<dict>? d = await httpMet.GetDictAsync(num, datesCorrection.toCorrectDate(LocalLastGetUpdate.ToString()));
                if (d != null)
                {
                    database.WriteDictFromServer(d);
                    result.dictCount = d.Count;
                    Debug.WriteLine($"------> Received words {t.Count} Time: {LocalLastGetUpdate}");
                }

                else return result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error------> {ex}");
                if (ex.Message.Contains("UNIQUE"))
                {
                    Debug.WriteLine("......> UNIQUE Exception");
                    result.success = true;
                    return result; //it is not error
                }
                return result;
            }
            finally { database.onIteration -= _onIter; }
            result.success = true;
            database.LastGetUpdate = DateTime.Now;
            Preferences.Set($"LastGetUpdateTime{database.BDID}", database.LastGetUpdate);
            return result;
        }
        private async Task StartResume()
        {
            await PostAsync();                //send data if was unable do it last time (didn't have internet connection)
            await GetAsync();
        }
        public App()
        {
            InitializeComponent();
            SetDatabasename();

            string offlineDict = Path.Combine(APPFOLDER, OFFLINEDICT);
            Directory.CreateDirectory(Path.GetDirectoryName(offlineDict));
            CopyFilesFromResource(offlineDict, "OfflineDict.db");
            offliner = new Offliner(offlineDict);

            Database.LastPostUpdate = Preferences.Get($"LastPostUpdateTime{database.BDID}", DateTime.Now);
            Database.LastGetUpdate = Preferences.Get($"LastGetUpdateTime{database.BDID}", DateTime.Now);
            //Database.LastGetUpdate = DateTime.Parse("2026-09-04 15:10:48");
            //httpMet = new HttpMethods();
#pragma warning disable CS0618 // Тип или член устарел
            MainPage = new LoadingPage();
#pragma warning restore CS0618 // Тип или член устарел

        }
        public async Task DoSyncronization()
        {
#pragma warning disable CS0618 // Тип или член устарел
            if (MainPage is not LoadingPage)
                MainPage = new LoadingPage();
#pragma warning restore CS0618 // Тип или член устарел
            StartSynchr = Preferences.Get("DoSynchronization", true);
            if (StartSynchr)
            {
                try
                {
                    await StartResume();          // ждём завершения синхронизации
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"StartResume error: {ex}");
                }
                finally
                {
                    // Только после синхронизации показываем основную страницу
                    MainPage = new Flyout_Page();
                }
            } else MainPage = new Flyout_Page();
        }
        protected override async void OnStart()
        {
            await DoSyncronization();
        }
        protected override void OnSleep()
        {
            if (StartSynchr)
                Task.Run(async () =>
                {
                    await GetAsync();
                    await PostAsync();

                });
        }
        protected override void OnResume()
        {
            //Task.Run(async () => await StartResume());
        }
    }
}
