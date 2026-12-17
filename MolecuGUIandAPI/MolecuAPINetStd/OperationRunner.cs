using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace MolecuAPINetStd
{
    internal class OperationRunner
    {   
        private readonly IOperationRunnerContext context;
        private readonly Func<Status, Status, int, bool> handleResult;

        public OperationRunner(IOperationRunnerContext context, Func<Status, Status, int, bool> handleResult)
        {
            this.context = context;
            this.handleResult = handleResult;
        }

        public async Task RunAsync(Func<int, int> longRunningOperation, Status successState, Status errorState)
        {
            if (!IsConnected())
                return;

            context.PreviousAppState = context.AppState;
            context.AppState = Status.ST_Busy;

            short p = 101;
            int t = await Task.Run(() => longRunningOperation(p));

            bool success = handleResult(successState, errorState, t);
            context.ErrCode = success ? (int)ErrorCodesMaster.Success : (int)ErrorCodesMaster.CommandError;
            context.ErrString = MolecuErrorCodes.GetErrorMessage(context.ErrCode);
        }

        private bool IsConnected()
        {
            if ((context.CommunicationStatus.UDPStat == CommStatusValues.COMM_Disconnected) ||
                (context.CommunicationStatus.USARStat == CommStatusValues.COMM_Disconnected))
            {
                context.ErrCode = (int)ErrorCodesMaster.NotConnected;
                context.ErrString = MolecuErrorCodes.GetErrorMessage(context.ErrCode);
                return false;
            }
            return true;
        }
    }

   public interface IOperationRunnerContext
    {
        int ErrCode { get; set; }
        string ErrString { get; set; }
        Status AppState { get; set; }
        Status PreviousAppState { get; set; }
        CommStatus CommunicationStatus { get; }
    }

}
