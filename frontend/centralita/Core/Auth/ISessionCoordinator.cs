using System;
using centralita.Core.Services;

namespace centralita.Core.Auth;

public interface ISessionCoordinator
{
    event Action? SessionExpired;
    string? AccessToken { get; }
    string? UserName { get; }
    RolUsuario Role { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    void Start(string token,string userName,RolUsuario role);
    void Close();
    void Expire(string message);
    string? ConsumePendingMessage();
}

public sealed class DesktopSessionCoordinator(DesktopApiContext apiContext) : ISessionCoordinator, Centralita.ApiClient.IApiUnauthorizedHandler
{
    private string? _pendingMessage;
    public event Action? SessionExpired;
    public string? AccessToken=>apiContext.AccessToken;public string? UserName{get;private set;}public RolUsuario Role{get;private set;}=RolUsuario.Desconocido;
    public bool IsAuthenticated=>!string.IsNullOrWhiteSpace(AccessToken);public bool IsAdmin=>Role==RolUsuario.Admin;
    public void Start(string token,string userName,RolUsuario role){apiContext.SetAccessToken(token);UserName=userName;Role=role;}
    public void Close(){apiContext.CancelSessionOperations();apiContext.SetAccessToken(null);UserName=null;Role=RolUsuario.Desconocido;}
    public void Expire(string message){if(!IsAuthenticated)return;_pendingMessage=message;Close();SessionExpired?.Invoke();}
    public string? ConsumePendingMessage(){string? value=_pendingMessage;_pendingMessage=null;return value;}
    public void OnUnauthorized()=>Expire("Tu sesión ha caducado o ha sido invalidada. Vuelve a iniciar sesión.");
}
