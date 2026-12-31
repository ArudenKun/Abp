using System;

namespace Volo.Abp.AspNet.RealTime;

public class OnlineClientEventArgs : EventArgs
{
    public IOnlineClient Client { get; }

    public OnlineClientEventArgs(IOnlineClient client)
    {
        Client = Check.NotNull(client, nameof(client));
    }
}

public class OnlineUserEventArgs : OnlineClientEventArgs
{
    public IUserIdentifier? User { get; }

    public OnlineUserEventArgs(IUserIdentifier? user, IOnlineClient client)
        : base(client)
    {
        User = user;
    }
}
