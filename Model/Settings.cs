using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace biblioteca.Model
{
    public class WindowSettings
    {
        public double Width {
            get; set;
        }
        public double Height {
            get; set;
        }
        public double X {
            get; set;
        }
        public double Y {
            get; set;
        }
    }

    public class Settings
    {
        public string FormatList { get; set; } = "List";
        public string ThemeMode { get; set; } = "Light";
        public WindowSettings? WindowSettings {
            get; set;
        }
        public string ConnectionOnline { get; set; } = @"Host=ep-round-lake-bd7ddrly-pooler.c-8.us-east-2.aws.neon.tech;Database=biblioteca;Username=neondb_owner;Password=npg_GAObdK7Zrp3X;SSL Mode=Require";
        public string ConnectionOffline { get; set; } = @"Host=localhost;Port=5432;Database=biblioteca;Username=postgres;Password=airosa";
    }
}