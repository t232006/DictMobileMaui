using DictMobile.models;
using IndDictionary;
using IndDictionary.addition;
using SQLite;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;

namespace DictMobile.Databases
{
	public enum WhatToShow { words, phrases, alltogether }
	public enum WhatToSelect { dates, topics }
	public class baseManipulation: INotifyPropertyChanged
	{
		private uint FBDID;
		//private bool showAll;
		private WhatToShow wts;
		private DateTime _LastPostUpdate;
		private DateTime _LastGetUpdate;

		private double _progress;
		public double Progress
		{
			get => _progress;
			set
			{
				if (_progress != value)
				{
					_progress = value;
					OnPropertyChanged();
				}
			}
		}
		private void ProgressUpdate()
		{
            int total = database.Table<dict>().Where(r => r.IsDeleted == false && r.Usersel == true).Sum(r => r.Grade);
            int potential = database.Table<dict>().Where(r => r.IsDeleted == false && r.Usersel == true).Count() * 6;
            Progress = potential>0? (double) total / potential : 0;
        }

		public static readonly BindableProperty ProgressProperty =
			BindableProperty.Create("Progress",
				typeof(double),
				typeof(baseManipulation), 0.0);

        public DateTime LastPostUpdate { set => _LastPostUpdate = value; get => _LastPostUpdate; }
		public DateTime LastGetUpdate { set => _LastGetUpdate = value; get => _LastGetUpdate; }
        public uint BDID { get => FBDID; }
		SQLiteConnection database;
		public bool toReboot = false;
		List<dict> itemsD;
		List<topic> itemsT;

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Progress"));
        }

        public baseManipulation(string databasePath)
		{
			database = new SQLiteConnection(databasePath);
			itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
			itemsT = database.Table<topic>().Where(d => d.IsDeleted == false).ToList();

			if (itemsD.Any())
			{
                //LastPostUpdate = LastGetUpdate;
                FBDID = (uint)itemsD.Select(d => d.DBID).First()!;
			}
			else
			{
				Random r = new Random();
				FBDID = (uint)r.Next(1, 16777215);
			}
			ProgressUpdate();
		}
		public void GetReward(int id, bool increase)
		{
			dict? item = findOneRecord(id);
			if (item != null)
			{
				if (increase)
				{
					if (item.Grade < 6) item.Grade += 1;
				}
				else
				{
					if (item.Grade > 0) item.Grade -= 1;
				}
				saveRecD(item, false);
				ProgressUpdate();
			}
		}
		public void dispose()
		{
			database.Dispose();
		}
		private IEnumerable<dict> showTableDict(bool _showAll, WhatToShow _wts)
		{
            //wts = _wts;
            //showAll = _showAll;

              return itemsD
				.Where(d => _showAll || d.Usersel)
                .Where(d => _wts switch
                {
                    WhatToShow.words => !d.Phrase,
                    WhatToShow.phrases => d.Phrase,
                    _ => true
                })
                .ToList();

        }

		public async Task<IEnumerable<dict>> showTableDictAsync(bool allrec, WhatToShow wts)
		{
			this.wts = wts;
			var result = itemsD.Where(u => u.Usersel || allrec).ToList();
			switch (wts)
			{
				case WhatToShow.words:
					result = result.Where(u => u.Phrase == false).ToList();
					break;
				case WhatToShow.phrases:
					result = result.Where(u => u.Phrase == true).ToList();
					break;
			}
			return await Task.Run(() => result);

		}

		public IEnumerable<topic> showTableTopic()
		{
			return itemsT;
		}
		private int insert_update(dict item, dict oldItem) //soft
		{
            int id = -1;
            //item.Phrase = IsItPhrase.isItPhrase(item.Word) && IsItPhrase.isItPhrase(item.Translation);
			if (item.id != 0)
			{
				oldItem.IsDeleted = true;
				oldItem.Dirty = false;
				database.Update(oldItem);
                Debug.WriteLine("==insert_update==>Record '{0}' updating, old '{1}' is deleted", item.Word, oldItem.Word);
            }
			dict? t = database.Table<dict>().FirstOrDefault(r => r.Word == item.Word && r.Translation == item.Translation && r.Topic == item.Topic && r.IsDeleted == true);
			if (t!=null)
			{
				t.IsDeleted = false;
				id = database.Update(t)>0?t.id:-1;
				Debug.WriteLine("==insert_update==>Record '{0}' exists, isDeleted=false",item.Word);
				return id;
			}
			else
			{
				//item.DateRec = datesCorrection.toCorrectDate(DateTime.Today.ToString());
				item.DBID = FBDID;
				item.IsDeleted = false;
				//item.Modification_Time = null;
				//item.Dirty = false;
				try
				{
					dict newItem = new dict
					{
						DBID = item.DBID,
						Word = item.Word,
						Translation = item.Translation,
						Topic = item.Topic,
						Grade = item.Grade,
						Relevation = item.Relevation,
						IsDeleted = item.IsDeleted,
						Usersel = item.Usersel,
						DateRec = item.DateRec
					};
					id = database.Insert(newItem)>0?newItem.id:-1;
					Debug.WriteLine($"==insert_update==>Record '{0}' inserted", item.Word);
                }
				catch (Exception e){ Debug.WriteLine(e.ToString()); }	
				// обновляем кэш
				itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
				return id;
			}
			
			
		}
        private int insert_update(dict item)
        {
            if (item.id != 0)
            {
                database.Update(item);
                // обновляем кэш
                itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
                return item.id;
			}
			else
			{
				//item.DateRec = datesCorrection.toCorrectDate(DateTime.Today.ToString());
				item.DBID = FBDID;
				item.IsDeleted = false;
				int id = database.Insert(item);
            // обновляем кэш
				itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
				return id;
			}
            

        }
        public int saveRecD(dict item, bool togglePress)
		{
			if (item == null) return -1;
			if (togglePress) ProgressUpdate();
			return insert_update(item!);
		}
		public int saveRecD(dict item, dict oldItem, string topic)
		{
			if (item == null) return -1;

			int TopicID = database.Table<topic>().Where(t => t.Name == topic && t.IsDeleted==false).Select(t => t.id).FirstOrDefault();
			item.Topic = TopicID;

			return insert_update(item!, oldItem);

		}
		public int saveRecT(topic item)
		{
			int result;
			//item.Modification_Time = datesCorrection.toCorrectDate(DateTime.Now.ToString());
			if (item.id != 0)
			{
				database.Update(item);
				result = item.id;
			}
			else
			{
				item.DBID = FBDID;
				result = database.Insert(item);
                /*topic? t = database.Table<topic>().FirstOrDefault(r => r.Name == item.Name && r.IsDeleted == true);
				if (t != null)
				{
					t.IsDeleted = false;
					result = database.Update(t);
					Debug.WriteLine("---saveRecT---> The topic '{0}' have already exists. IsDeleted=false", item.Name);
				}
				else
				{
					item.DBID = FBDID;
					item.IsDeleted = false;
					result = database.Insert(item);
                    Debug.WriteLine("---saveRecT---> Topic '{0}' inserted", item.Name);
                }*/

            }
			itemsT = database.Table<topic>().Where(d => d.IsDeleted == false).ToList();
			return result;
		}
		public void deleteRecD(int id)
		{
			//int res = database.Delete<dict>(id);
			dict? temp = findOneRecord(id);
			if (temp == null) return;
			temp.IsDeleted = true;
			temp.Dirty = false;
			//temp.Modification_Time = datesCorrection.toCorrectDate(DateTime.Now.ToString());
			database.Update(temp);
			ProgressUpdate();
            Debug.WriteLine("Record '{0}' has deleted", temp.Word);
            // обновляем кэш
            itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
		}
		public void deleteRecT(string Name)
		{
			//int res = database.Delete<topic>(id);
			topic? temp = itemsT.First(s => s.Name == Name);
			temp.IsDeleted = true;
			temp.Dirty = false;
			//temp.Modification_Time = datesCorrection.toCorrectDate(DateTime.Now.ToString());
			database.Update(temp);
			Debug.WriteLine("Topic '{0}' has deleted", temp.Name);
			// обновляем кэш
			itemsT = database.Table<topic>().Where(d => d.IsDeleted == false).ToList();
		}
		public async Task<ObservableCollection<dict>> findRecordsAsync(string needle, Func<dict, string> _field)
		{
			var items = await Task.Run(() =>
				itemsD.Where(f => _field(f).Contains(needle,StringComparison.CurrentCultureIgnoreCase)).Select(s => s).ToList()
			);
			return new ObservableCollection<dict>(items);
		}
		public dict? findOneRecord(int id)
		{
			if (id != 0)
				return database.Get<dict>(id);
			else return null;
		}

		public string? getInfo(byte WhatExectly) //1-date, 2-count, 3-selected
		{
			string result = "";
			switch (WhatExectly)
			{
			case 1:
				{
					result = showTableDict(true, WhatToShow.alltogether).Count().ToString();
					break;
				}
			case 2:
					{
					try
					{
						result = showTableDict(true, WhatToShow.alltogether).Max(p => p.DateRec).ToString();
					}
					catch
					{
						result = "none";
					}
					break;
				}
			case 3:
				{
					result = showTableDict(true, WhatToShow.alltogether).Where(s => s.Usersel == true).Count().ToString();
					break;
				}
			}

			return result;

		}

		public void doSelectedToTopic(string Topic)
		{
			string curTime = datesCorrection.toCorrectDate(DateTime.Now.ToString());

            database.RunInTransaction(() =>
            {
                database.Execute("update dict set usersel=false where isDeleted=true");

                database.Execute(
                    "insert into dict (Word, Translation, Topic, DateRec, Score, Usersel, Phrase, Relevation, Spot, isDeleted, Modification_Time, DBID) " +
                    "with insTopic as (select distinct id from topic where name=?)" +
					"select Word, Translation, (select * from insTopic), DateRec, Score, false, Phrase, Relevation, Spot, false, ?, DBID " +
                    "from dict where usersel=true and topic not in insTopic",
                    Topic, curTime);

                database.Execute(
                    "update dict set isDeleted=true, modification_time=? where usersel=true",
                    curTime);

                database.Execute("update dict set usersel=false where isDeleted=true");
            });
        }

		public IEnumerable<dict> getSelected()
		{
			int count = itemsD.Where(d => d.Usersel == true).Count();
			if (count < 6)
			{
				database.Execute("Update Dict set Usersel=true where isDeleted=false");
				database.Commit();
			}
            itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
            return itemsD.Where(d => d.Usersel == true && 
									(wts switch
									{
										WhatToShow.phrases =>d.Phrase==true,
										WhatToShow.words =>d.Phrase==false,
										_=>true
									}))
				.ToList();
		}
		//------------forms list of dates or topics depending on T----------------------
		[Obsolete]
		public IEnumerable<T> showTopicsDates<T>() where T : new()
		{
			//showAll = _showAll;
			string request;
			if (typeof(T).Equals(typeof(dict)))
			{
				request = "select distinct DateRec, count(DateRec) as Amount from Dict " +
                    "where isDeleted=false and dict.isDeleted=false" +
					"group by DateRec";
				if (((App)Application.Current).ShowAll == false) request += " and Usersel=true ";
				return (IEnumerable<T>)database.Query<dict>(request).OrderByDescending(t => DateTime.Parse(t.DateRec));
			}
			else
			{
				request = "SELECT DISTINCT Name, count(Name) as Amount FROM Topic left JOIN Dict ON Topic.ID=Dict.Topic " +
                    "where topic.isDeleted=false and dict.isDeleted=false" +
					"group by name";
				if (((App)Application.Current).ShowAll == false) request += " and Usersel=true";
				return (IEnumerable<T>)database.Query<topic>(request).OrderByDescending(t => t.id);
			}
		}
		public IEnumerable<DateOrTopicClassAux> showTopicsDates(bool dates)
		{
			string request;
			if (dates)
			{
                request = "select distinct DateRec as DaOrTo, count(DateRec) as Amount from Dict where isDeleted=false";
                if (((App)Application.Current).ShowAll == false) request += " and Usersel=true ";
				request += " group by DateRec";
                return database.Query<DateOrTopicClassAux>(request).OrderByDescending(t => DateTime.Parse(t.DaOrTo));
			}
			else
			{
				request = "SELECT DISTINCT Name as DaOrTo, count(Word) as Amount FROM Topic left JOIN Dict ON Topic.ID = Dict.Topic and dict.isDeleted=false " +
					"where topic.isDeleted=false";
                if (((App)Application.Current).ShowAll == false) request += " and Usersel=true ";
                request += " group by Name";
                return database.Query<DateOrTopicClassAux>(request).OrderByDescending(t => t.DaOrTo);
            }
		}
		public bool AnySelection(WhatToShow wts)
		{
			return showTableDict(false, wts).Any();
		}
		public void ResetSelection()
		{
			database.Execute("Update Dict set Usersel=false");
			database.Commit();
			itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
		}
		public void ResetRating()
		{
			database.Execute("Update Dict set Score=0");
			database.Commit();
		}

		//------------------selects records from dict which are selected by user on form 
		string sql;
		public int selectDatesOrTopics(IEnumerable<DateOrTopicClassAux> datesList, WhatToSelect wtsel)
		{
			List<object> args = new();
			string Filter;
			var selectedList = datesList.Where(s => s.Spoted == true)
										.Select(s =>s.DaOrTo)
										.ToList();
			
			if (wtsel == WhatToSelect.dates)
			{
				Filter = $"DateRec in ({string.Join(",",Enumerable.Repeat("?",selectedList.Count))})";
				args.AddRange(selectedList.Cast<object>());
			}
			else
			{
				var topicsId = itemsT.Where(i => selectedList.Contains(i.Name))
										.Select(i => i.id)
										.ToList();
				Filter = $"Topic in ({string.Join(",", Enumerable.Repeat("?", topicsId.Count))})";
				args.AddRange(topicsId.Cast<object>());
			}
			
			string MainFilter = (((App)Application.Current).ShowAll==true)
									? $"UserSel=true or {Filter}"
									: $"UserSel=true and {Filter}";

			/*string PhraseFilter = wts switch
			{
				WhatToShow.phrases => "phrase = true",
				WhatToShow.words => "phrase = false",
				_ => "true"
			};*/


			sql = $"update dict " +
				$"set usersel=case " +
				$"when isDeleted=false " +
				$" AND {MainFilter} " +
				//$" AND {PhraseFilter}" +
				$" THEN true ELSE false" +
				$" END";
			database.Execute(sql, args.ToArray());

            itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();
			return itemsD.Where(i => i.Usersel == true).Count();
        }

		public IEnumerable<DictVM> ListDictToPost()
		{
			string trueDate = datesCorrection.toCorrectDate(_LastPostUpdate.ToString());
			string query = $"SELECT d.DBID, Word, Translation, Name as TopicName, DateRec, Score, Usersel, Phrase, Relevation, d.IsDeleted, d.Modification_Time " +
				$"from dict d join topic t on d.Topic=t.Id " +
				$"where d.Dirty=false and d.Modification_time>?";

			return database.Query<DictVM>(query, trueDate);
		}

		public IEnumerable<topic> ListTopicToPost()
		{
			string trueDate = datesCorrection.toCorrectDate(_LastPostUpdate.ToString());
			string query = $"SELECT DBID, Name, IsDeleted, Modification_Time from topic where dirty=false and Modification_time>?";
			return database.Query<topic>(query, trueDate);

		}
		public void WriteTopicFromServer(List<topic> topics)
		{
			foreach (topic t in topics)
			{
				try
				{
					if (t.IsDeleted == true)
					{
						topic tt = itemsT.First(r => r.Name == t.Name); 
						tt.IsDeleted = true;
						tt.Dirty = true;
						database.Update(tt);
						Debug.WriteLine("===WriteTopicFromServer===>Topic has deleted");
					}
					else
					{
						t.Dirty = true;
						saveRecT(t);
						Debug.WriteLine("===WriteTopicFromServer===>Topic has written");
					}
					
                }
				catch { }
				;
			}
			itemsT = database.Table<topic>().Where(d => d.IsDeleted == false).ToList();
		}
		public event Action<uint> onIteration;
		public void WriteDictFromServer(List<dict> dict)
		{
			uint recordCount = (uint)dict.Count;
			uint iteration = 0;
			foreach (dict d in dict)
			{
				iteration++;
				try
				{
					dict? dd = itemsD.FirstOrDefault(r => r.Word == d.Word && r.Translation == d.Translation && r.Topic == d.Topic);
					if (d.IsDeleted == false)  //new record or topic
					{
						if (dd != null) continue; // not to insert existing record
						d.Dirty = true;
						saveRecD(d, false);
						Debug.WriteLine("===WriteDictFromServer===>Record has written");  
					}
					else
					{
						if (dd != null)
						{
							dd.IsDeleted = true;
							dd.Dirty = true;
							database.Update(dd);
							Debug.WriteLine("===WriteDictFromServer===>Record has deleted");
						}
                    }
					
				}
				catch (SQLiteException ex) when (ex.Message.Contains("UNIQUE"))
				{
                    dict dd = itemsD.First(r => r.Word == d.Word && r.Translation == d.Translation); //when record is recovered
					dd.IsDeleted = d.IsDeleted;
					database.Update(dd);
                    Debug.WriteLine("UNIQUE on WriteDictServer"); 
				}
				uint progress = (recordCount << 16) | iteration;
				onIteration?.Invoke(progress);
			}
			itemsD = database.Table<dict>().Where(d => d.IsDeleted == false).ToList();

		}
	}
}
