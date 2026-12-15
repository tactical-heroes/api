# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Domain

1. `ExternalStronglyTypedIds_Should_HaveAnOwnerInAnotherModule_When_Declared` —
    strongly typed ID для межмодульной ссылки должен указывать на существующий
    aggregate root или entity в другом Domain-модуле. Например,
    `FileManager.Domain.Users.UserId` ссылается на `User` из Identity.Domain.

## Application

2. `UseCaseParticipants_Should_FollowRoleSuffixes_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет суффиксы handler и validator для сценариев с абстрактными или
    открытыми generic-типами либо участниками из других модулей.

3. `UseCaseParts_Should_ShareOneFeatureFolder_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет число, имена и совместное размещение handler и validator для
    сценариев с абстрактными или открытыми generic-типами либо участниками из
    других модулей.

4. `Abstractions_Should_MatchSourceFiles_When_DeclaredInDomainOrApplication` —
    в Domain папки и namespace `Abstractions` содержат только абстракции
    с соответствующими файлами. В Domain и Application каждый исходный файл
    в `Abstractions` должен соответствовать объявлению в этом namespace.

## Infrastructure

5. `RepositoryContracts_Should_BeVisibleToInfrastructure_When_ModulesAreDiscovered`
    — набор проектов Infrastructure соответствует обнаруженным модулям.
    Компилятору каждого проекта доступны сборки Domain и Application своего
    модуля и все их интерфейсы репозиториев. Во всём решении есть хотя бы
    один такой интерфейс.

6. `PersistenceTypes_Should_HaveSourceDeclarations_When_InfrastructureIsScanned`
    — в Infrastructure есть реализации read- и write-репозиториев, mapper и
    sorting, модели чтения БД, EF-конфигурации (в том числе аудируемые),
    read- и write-контексты. У каждого типа есть исходное объявление
    в проекте за пределами `Migrations`.

7. `ReadModelComponents_Should_MatchApplicationSourcePaths_When_Declared`
    — для каждого mapper и sorting в проекте Application того же модуля
    найдена соответствующая ReadModel. Физический путь
    `<Feature>/Read/<UseCase>` определяет feature и сценарий компонента.
    Для `<Feature>/Common/ReadModels` используется общий сценарий `Common`.

## Presentation

8. `AggregateRoots_Should_HaveEndpointGroups_When_Declared` — каждый
    aggregate root должен иметь ровно одну такую группу в
    `Presentation/Features/<AggregatePlural>` своего модуля.

## Дополнительные архитектурные гарантии

9. `EndpointMappings_Should_DeclareAuthorizationIntent_When_Mapped` — каждый
     route endpoint должен явно вызвать `RequireAuthorization()` или
     `AllowAnonymous()`, либо наследовать такое решение от своей endpoint group.

10. `EndpointNames_Should_BeUnique_When_Mapped` — итоговые имена endpoint,
     включая явно заданные через `WithName`, должны быть уникальны.

11. `EndpointRoutes_Should_BeUnique_When_Mapped` — сочетание API version, HTTP
     method и полного route endpoint group + endpoint должно быть уникально.

12. `EndpointMappings_Should_NotRepeatGroupAuthorization_When_AuthorizationMatches`
     — endpoint не должен повторять тот же `RequireAuthorization` или
     `AllowAnonymous`, который уже объявлен его endpoint group.

## Пагинация и сортировка

13. `QueryValidators_Should_AttachMatchingChildValidators_When_QueryingParametersArePresent`
     — у Query должен быть validator, подключающий `PaginationParametersValidator`
     к свойству пагинации и `<ReadModel>SortingValidator` к свойству сортировки.
     ReadModel определяется по результату Query. Для обёртки с одним свойством
     `PaginationResult<T>` берётся тип элемента страницы. Sorting-validator должен
     наследовать `SortingParametersValidator`. Проверяется фактическое подключение
     дочерних validators, а не только наличие их классов.

## Сортировка по умолчанию

14. `ReadModelSorting_Should_BeNonempty_When_DefaultSortingIsDeclared` —
     реализации `IReadModelSorting<>` должны задавать непустой `DefaultSorting`.
     Наличие `Id` и сортировка по нему не требуются. Уникальность итогового
     порядка этот архитектурный тест не доказывает; для стабильной пагинации
     её нужно обеспечивать подходящими полями конкретной модели и проверять
     интеграционными тестами.

## Согласованность входа и результата пагинации

15. `Endpoints_Should_PairPaginationParametersAndResponses_When_Mapped` —
     наличие `PaginationParameters` у обработчика, зарегистрированного через
     `EndpointMapBuilder`, должно совпадать с декларацией пагинированного
     ответа в `Produces` и передачей такого ответа в `TypedResults.Ok`.
     `PaginationResult<TResponse>` может быть самим ответом или единственным
     публичным свойством страницы внутри ответа.
     Проверяется каждая регистрация маршрута. Это позволяет проверять текущие
     endpoints с возвращаемым типом `Task<IResult>`, не раскрывающим HTTP body.
