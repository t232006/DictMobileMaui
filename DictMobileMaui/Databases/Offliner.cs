using DictMobile.models;
using IndDictionary;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DictMobile.Databases
{
    public class Entry
    {
        public string word { get; set; }
        public string translation { get; set; }
    }
    [Table ("rus_eng")]
    public class Rus_eng : Entry;
    [Table ("eng_rus")]
    public class Eng_rus : Entry;
    public class Offliner
    {
        SQLiteConnection database;
        public List<Rus_eng> RusEng;
        public List<Eng_rus> EngRus;
        public Offliner(string dbPath)
        {
            database = new SQLiteConnection(dbPath);
            RusEng = database.Table<Rus_eng>().ToList();
            EngRus = database.Table<Eng_rus>().ToList();
        }
        public List<dict> findEnglish(string Russian)
        {
            //List<Rus_eng> temp = 
            //    return RusEng.Where(e => e.word == Russian).Select((w,t)=> new { w.word, t.translation }).ToList();
            return (from i in RusEng
                   where i.word == Russian.ToLower()
                   select new dict
                   { 
                      Word = i.word,
                      Translation = i.translation,
                   }).ToList();

        }
        public List<dict> findRussian(string English)
        {
            return EngRus
                .Where(e => e.word == English.ToLower())
                .Select((e)=>new dict{ Word = e.translation, Translation = e.word }) //opposit 
                .ToList();
        }
    }
}
