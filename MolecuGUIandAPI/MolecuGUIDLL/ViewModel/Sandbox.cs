using CommonServiceLocator;
using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Xml.Linq;
using static MolecuAPINetStd.AppStateMachine;

namespace MolekuGUIDLL.ViewModel
{

    public class Sandbox : ObservableObject
    {




        public class MyClass
        {
            public static bool MyStaticBool { get; set; } = false; 
            public bool IsMyBoolPropertyTrue()
            {
                return MyStaticBool;
            }
        }



    }
}
