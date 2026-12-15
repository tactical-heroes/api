# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Application

1. `UseCaseParticipants_Should_FollowRoleSuffixes_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет суффиксы handler и validator для сценариев с абстрактными или
    открытыми generic-типами либо участниками из других модулей.

2. `UseCaseParts_Should_ShareOneFeatureFolder_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет число, имена и совместное размещение handler и validator для
    сценариев с абстрактными или открытыми generic-типами либо участниками из
    других модулей.

3. `Abstractions_Should_MatchSourceFiles_When_DeclaredInDomainOrApplication` —
    в Domain папки и namespace `Abstractions` содержат только абстракции
    с соответствующими файлами. В Domain и Application каждый исходный файл
    в `Abstractions` должен соответствовать объявлению в этом namespace.

## Infrastructure

4. `PersistenceTypes_Should_HaveSourceDeclarations_When_InfrastructureIsScanned`
    — в Infrastructure есть реализации read- и write-репозиториев, mapper и
    sorting, модели чтения БД, EF-конфигурации (в том числе аудируемые),
    read- и write-контексты. У каждого типа есть исходное объявление
    в проекте за пределами `Migrations`.

5. `ReadModelComponents_Should_MatchApplicationSourcePaths_When_Declared`
    — для каждого mapper и sorting в проекте Application того же модуля
    найдена соответствующая ReadModel. Физический путь
    `<Feature>/Read/<UseCase>` определяет feature и сценарий компонента.
    Для `<Feature>/Common/ReadModels` используется общий сценарий `Common`.

## Дополнительные архитектурные гарантии

6. `EndpointNames_Should_BeUnique_When_Mapped` — итоговые имена endpoint,
     включая явно заданные через `WithName`, должны быть уникальны.

7. `EndpointRoutes_Should_BeUnique_When_Mapped` — сочетание API version, HTTP
     method и полного route endpoint group + endpoint должно быть уникально.

8. `EndpointMappings_Should_NotRepeatGroupAuthorization_When_AuthorizationMatches`
     — endpoint не должен повторять тот же `RequireAuthorization` или
     `AllowAnonymous`, который уже объявлен его endpoint group.

## Пагинация и сортировка

9. `QueryValidators_Should_AttachMatchingChildValidators_When_QueryingParametersArePresent`
     — у Query должен быть validator, подключающий `PaginationParametersValidator`
     к свойству пагинации и `<ReadModel>SortingValidator` к свойству сортировки.
     ReadModel определяется по результату Query. Для обёртки с одним свойством
     `PaginationResult<T>` берётся тип элемента страницы. Sorting-validator должен
     наследовать `SortingParametersValidator`. Проверяется фактическое подключение
     дочерних validators, а не только наличие их классов.

## Сортировка по умолчанию

10. `ReadModelSorting_Should_BeNonempty_When_DefaultSortingIsDeclared` —
     реализации `IReadModelSorting<>` должны задавать непустой `DefaultSorting`.
     Наличие `Id` и сортировка по нему не требуются. Уникальность итогового
     порядка этот архитектурный тест не доказывает; для стабильной пагинации
     её нужно обеспечивать подходящими полями конкретной модели и проверять
     интеграционными тестами.

## Проверки HTTP во время компиляции

`PANiXiDA.Core.Presentation.Http` 7.0.11 заменяет две локальные проверки:

- `PHTTP015` вместо `EndpointMappings_Should_DeclareAuthorizationIntent_When_Mapped`
  проверяет явное `RequireAuthorization()` или `AllowAnonymous()` для регистрации
  либо наследование решения от её группы. Правило учитывает доступный исходный код
  helper и callback, включая переданный builder и порядок применения политики.
- `PHTTP017` вместо `Endpoints_Should_PairPaginationParametersAndResponses_When_Mapped`
  требует статически разрешимый handler и согласованность `PaginationParameters`,
  пагинированного `Produces` с HTTP 200 и каждого успешного `TypedResults.Ok`.
  Страница может быть самим `PaginationResult<T>` или единственным публичным
  читаемым свойством страницы в DTO-обёртке. Проверяется также точный тип ответа.

Оба правила действуют в обычных исходниках, физических `.g.cs` и выводе source
generator; в `.editorconfig` категория `PHttp` настроена как ошибка для `src`.
Они не требуют наличия хотя бы одной регистрации или хотя бы одного endpoint
с пагинацией: эти inventory-ограничения сознательно удалены вместе с тестами.
`PHTTP016`, локальная проверка повторения групповой авторизации и проверки
уникальности имён и маршрутов сохранены.
