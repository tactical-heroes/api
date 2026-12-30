# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Контракты модулей

1. `ModuleApis_Should_BeImplementedInOwningPresentation_When_ApiContractsAreDeclared` —
    в сборках Contracts есть публичные интерфейсы с суффиксом `Api`.
    У каждого из них ровно одна реализация в Presentation своего модуля.
