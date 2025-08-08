using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatApplication.Core.Interfaces
{
    public interface IStockRequestPublisher
    {
        Task PublishStockRequestAsync(Guid chatRoomId, string symbol);
    }
}
