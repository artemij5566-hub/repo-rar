Repo rar — готовая сборка (Release)

Содержимое этой папки — результат dotnet build -c Release (exe, dll, json).

Установка в профиль пользователя и ярлык на рабочий стол:
  powershell -ExecutionPolicy Bypass -File .\Install-RepoRar.ps1

Иконка приложения пересобирается из tools\GenerateRepoRarIco.ps1 перед каждой сборкой.
