using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MolekuGUIDLL.Controls
{
    public interface IUINotification
    {
        void NotifyUpdateMeasurementList();
    }
    
    public interface IStateUINotification
    {
        void MasterStateChanged();
    }
}
