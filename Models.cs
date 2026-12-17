using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace NectorPC
{
    // Property names match the JSON keys used by the iPhone app.
    public class Lesson
    {
        public int id { get; set; }
        public string t { get; set; }
        public string c { get; set; }
    }

    public class Question
    {
        public int id { get; set; }
        public int l { get; set; }
        public string q { get; set; }
        public List<string> o { get; set; }
        public int a { get; set; }
    }

    public class Practical
    {
        public int id { get; set; }
        public string t { get; set; }
        public string level { get; set; }
        public int mins { get; set; }
        public string tab { get; set; }
        public string goal { get; set; }
        public List<string> steps { get; set; }
        public string example { get; set; }
        public List<string> checks { get; set; }
    }

    public static class AppData
    {
        public static List<Lesson> Lessons = new List<Lesson>();
        public static List<Question> Questions = new List<Question>();
        public static List<Practical> Practicals = new List<Practical>();

        public static string DataDir
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data"); }
        }

        private static List<T> Load<T>(string name)
        {
            string path = Path.Combine(DataDir, name + ".json");
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            return ser.Deserialize<List<T>>(File.ReadAllText(path, Encoding.UTF8));
        }

        public static void LoadAll()
        {
            Lessons = Load<Lesson>("lessons");
            Questions = Load<Question>("questions");
            Practicals = Load<Practical>("practical");
        }
    }
}
