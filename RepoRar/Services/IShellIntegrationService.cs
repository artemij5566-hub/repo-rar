namespace RepoRar.Services;



/// <summary>Интеграция с проводником Windows: контекстное меню, ассоциации, иконки.</summary>

public interface IShellIntegrationService

{

    /// <summary>Командная строка для ручной записи в реестр.</summary>

    string GetSuggestedContextMenuCommand();



    /// <summary>Регистрация в HKCU: пункт «Распаковать через Repo rar», ProgId с иконкой и открытие по двойному щелчку для поддерживаемых расширений.</summary>

    Task<ShellIntegrationResult> TryRegisterWindowsIntegrationAsync(CancellationToken cancellationToken = default);



    /// <summary>Удаляет записи Repo rar из HKCU (меню, ProgId, ассоциации, если они указывали на Repo rar).</summary>

    Task<ShellIntegrationResult> TryUnregisterWindowsIntegrationAsync(CancellationToken cancellationToken = default);

}



public sealed record ShellIntegrationResult(bool Success, string Message);


