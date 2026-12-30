# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Infrastructure

1. `PersistenceTypes_Should_HaveSourceDeclarations_When_InfrastructureIsScanned`
    — в Infrastructure есть реализации read- и write-репозиториев, mapper и
    sorting, модели чтения БД, EF-конфигурации (в том числе аудируемые),
    read- и write-контексты. У каждого типа есть исходное объявление
    в проекте за пределами `Migrations`.

## Пагинация и сортировка

2. `QueriesWithParameter_Should_Exist_When_ProductionAssembliesAreScanned` —
    для каждого из типов `PaginationParameters` и `SortingParameters` есть
    хотя бы один запрос со свойством этого типа.

## Контракты модулей

3. `ModuleApis_Should_BeImplementedInOwningPresentation_When_ApiContractsAreDeclared` —
    в сборках Contracts есть публичные интерфейсы с суффиксом `Api`.
    У каждого из них ровно одна реализация в Presentation своего модуля.
