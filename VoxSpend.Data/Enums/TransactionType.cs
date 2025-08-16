using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VoxSpend.Data.Enums
{
    public enum TransactionType
    {
        Expense,
        Income,
        TransferOut, // Money leaving an account via transfer
        TransferIn   // Money entering an account via transfer
    }
}
