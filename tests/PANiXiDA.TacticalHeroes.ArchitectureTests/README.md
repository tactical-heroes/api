# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation, а также единый формат тестов.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Границы слоёв и модулей

1. `ContractsLayer_Should_NotDependOnModuleLayersOrHost_When_Validated` — типы
   `Contracts` не должны зависеть от `Domain`, `Application`, `Infrastructure`,
   `Presentation`, `Host` или `Common`. Контракты остаются независимой границей модуля.

2. `ContractsProjects_Should_NotReferenceOtherProjects_When_Validated` — ни один
   проект `Contracts` не должен содержать `ProjectReference`, включая ссылки
   на `Common` и Contracts других модулей.

3. `ContractsLayer_Should_OnlyBeUsedByInfrastructurePresentationAndHost_When_Validated` — типы
   `Contracts` могут использоваться в `Infrastructure`, `Presentation`, `Host` и внутри
   самих контрактов. Host использует контракты в сгенерированных обработчиках Wolverine.
   Для `Domain`, `Application` и `Common` зависимости на типы контрактов запрещены.

4. `ProjectReferences_Should_UseContractsOnlyFromInfrastructurePresentationAndHost_When_Validated`
   — среди production-проектов только `Infrastructure`, `Presentation` и `Host` могут
   содержать прямые ссылки на `Contracts` своего или другого модуля. Ссылки тестовых
   проектов не ограничиваются.

5. `CommonLayer_Should_NotDependOnModuleLayersOrHost_When_Validated` — типы
   `Common` не должны зависеть от слоёв модулей или `Host`.

6. `CommonProject_Should_NotReferenceOtherProjects_When_Validated` — `Common`
   не должен содержать `ProjectReference` на другие проекты решения.

7. `DomainLayer_Should_NotDependOnOuterLayers_When_Validated` — типы слоя
   `Domain` не должны зависеть от `Contracts`, `Application`, `Infrastructure`,
   `Presentation`, `Host` или `Common`. Разрешены сам Domain и общие внешние
   доменные абстракции.

8. `ApplicationLayer_Should_DependOnlyOnDomainAndSharedAbstractions_When_Validated`
   — типы слоя `Application` не должны зависеть от `Contracts`, `Infrastructure`,
   `Presentation` или `Host`. Разрешены свой Domain, Common и общие прикладные абстракции.

9. `InfrastructureLayer_Should_NotDependOnPresentationOrHost_When_Validated` —
   типы слоя `Infrastructure` не должны зависеть от `Presentation` или `Host`.

10. `PresentationLayer_Should_NotDependOnDomainInfrastructureOrHost_When_Validated`
    — типы слоя `Presentation` не должны напрямую зависеть от `Domain`,
    `Infrastructure` или `Host`. Взаимодействие с бизнес-логикой выполняется через
    Application; доступны Contracts и общие определения Common.

11. `Modules_Should_HaveAllExpectedLayerAssemblies_When_Discovered` — каждый
    обнаруженный модуль должен содержать пять сборок с одинаковым префиксом:
    `.Contracts`, `.Domain`, `.Application`, `.Infrastructure` и `.Presentation`.

12. `ModuleLayers_Should_NotDependOnOtherModuleInternals_When_Validated` — типы
    внутренних слоёв одного модуля не должны зависеть от внутренних слоёв другого.
    Межмодульные зависимости разрешены через Contracts в Infrastructure и Presentation.

13. `ModuleProjectReferences_Should_FollowAllowedDependencies_When_Validated` —
    прямые `ProjectReference` модулей должны соответствовать следующему графу:
    `Contracts` и `Domain` не ссылаются на проекты решения; `Application` — на свой
    `Domain`; `Infrastructure` — на свои `Domain` и `Application`, а также на
    `Contracts` своего или другого модуля; `Presentation` — на свой `Application`
    и `Contracts` своего или другого модуля.
    `Common` доступен Application, Infrastructure, Presentation и Host; Domain
    ссылаться на него не может, а Contracts остаётся без зависимостей на проекты.

14. `Modules_Should_HaveHostConfigurationsInModulesDirectory_When_Discovered` —
    каждый обнаруженный модуль должен иметь `<Module>ModuleConfiguration` в
    `Host/Configurations/Modules`.

## Domain

15. `DomainTypes_Should_HaveMatchingUnitTestFiles_When_DomainTypesAreDeclared` —
    каждый aggregate root, entity, value object, strongly typed ID и
    `Enumeration<>` должен иметь отдельный файл unit-тестов. Путь файла повторяет
    модуль, относительный namespace и имя доменного типа.

16. `DomainUnitTests_Should_CoverEveryAccessibleMethod_When_DomainMethodsAreDeclared`
    — для каждого публичного, internal или protected internal доменного метода
    должен существовать тестовый метод с префиксом
    `<ИмяМетода>_Should_`. Для перегрузок требуется соответствующее количество
    тестовых методов.

17. `AggregateRoots_Should_HaveSingularNamesAndPluralDirectories_When_Declared`
    — имя типа aggregate root должно быть в единственном числе, а его namespace
    и физическая папка — во множественном. Например, aggregate root `User`
    размещается в `Users/User.cs`, а `Faction` — в `Factions/Faction.cs`.

18. `DomainEvents_Should_RequireImmutableCollectionsAndElements_When_CollectionsAreDeclared`
    проверяет допустимые и недопустимые варианты коллекций на тестовых событиях,
    включая вложенные коллекции и изменяемые элементы, ключи и значения.
    Поскольку анализ состояния общий, те же ограничения коллекций действуют
    и для VO, strongly typed ID и перечислений.

19. `StronglyTypedIds_Should_MatchOwnerNamesAndLocations_When_Declared` —
    strongly typed ID каждого aggregate root или entity называется
    `<OwnerName>Id`, реализует `IStronglyTypedId` и лежит в той же папке и
    namespace, что и владелец. Например, `UserId` лежит рядом с `User`, а
    `UserClaimId` — рядом с `UserClaim`. Для ссылки на владельца из другого
    модуля разрешён локальный ID без своего aggregate root или entity: он
    называется `<OwnerName>Id`, лежит в `Domain/<OwnerPlural>` и используется
    свойством aggregate root или entity текущего модуля, в том числе nullable.
    Например, `FileManager.Domain.Users.UserId` ссылается на пользователя Identity,
    не требуя локального `User`. Неиспользуемые strongly typed ID запрещены.

20. `Repositories_Should_ResideInDomainAbstractions_When_Declared` — интерфейс,
    наследующий `IRepository<,>`, должен находиться в Domain в папке и
    namespace `Abstractions`.

21. `Repositories_Should_MatchPluralAggregateNames_When_Declared` — интерфейс,
    наследующий `IRepository<,>`, должен называться
    `I<AggregatePlural>Repository` и находиться в одноимённой feature-папке.
    Корректное английское множественное число строится через Humanizer.

22. `ConstructorParameters_Should_FollowTypeBasedNaming_When_RepositoryIsInjected`
    — параметр конструктора типа repository именуется по типу интерфейса без
    начальной `I` и с маленькой первой буквы: `IFactionsRepository`
    превращается в `factionsRepository`.

23. `ImmutableState_Should_ValidateFieldsRecursively_When_StateShapeVaries` —
    проверка рекурсивного анализа на изменяемых полях, readonly-ссылках на
    изменяемые объекты, приватных полях базового класса, структурах, nullable
    и циклических графах типов, а также на записываемых и read-only ref-возвратах.
    `init` допустим для состояния событий;
    у VO, ID и перечислений он запрещён отдельными правилами свойств.

## Application

24. `UseCaseParticipants_Should_FollowRoleSuffixes_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет суффиксы handler и validator для сценариев с абстрактными или
    открытыми generic-типами либо участниками из других модулей.

25. `UseCaseParts_Should_ShareOneFeatureFolder_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет число, имена и совместное размещение handler и validator для
    сценариев с абстрактными или открытыми generic-типами либо участниками из
    других модулей.

26. `Abstractions_Should_MatchSourceFiles_When_DeclaredInDomainOrApplication` —
    в Domain папки и namespace `Abstractions` содержат только абстракции
    с соответствующими файлами. В Domain и Application каждый исходный файл
    в `Abstractions` должен соответствовать объявлению в этом namespace.

27. `ReadRepositories_Should_BelongToApplication_When_Declared` —
    интерфейсы, наследующие `IReadRepository<>`, запрещены вне слоя Application.

28. `ReadRepositoryMethods_Should_ReturnReadModels_When_ReturnedByReference` —
    для возвращаемых по ссылке результатов read repository разрешены только
    read model и их обёртки. Идентификаторы и предикаты возвращаются по значению.

29. `ApplicationHandlers_Should_HaveMatchingUnitTestFiles_When_HandlersAreDeclared`
    — каждый конкретный `ICommandHandler<,>`, `IQueryHandler<,>` или
    `IEventHandler<>` в Application должен иметь отдельный файл unit-тестов.
    Путь файла повторяет модуль, относительный namespace и имя handler.

30. `ApplicationHandlerUnitTests_Should_CoverEveryHandlerMethod_When_HandlersAreDeclared`
    — для каждого метода реализуемого handler-контракта должен существовать
    тестовый метод с префиксом `<ИмяМетода>_Should_`. Для перегрузок учитывается
    количество методов с одинаковым именем.

31. `CommandAndQueryHandlers_Should_HaveValidators_When_RequestsHaveUnboundTypeParameters`
    — проверяет наличие `IValidator<TRequest>` для handler с запросами,
    содержащими незакрытые generic-параметры.

32. `ApplicationValidators_Should_HaveMatchingUnitTestFiles_When_ValidatorsAreDeclared`
    — каждая конкретная реализация `IValidator<T>` в Application должна иметь
    отдельный непустой файл unit-тестов по пути, соответствующему её модулю,
    namespace и имени. Это включает валидаторы фильтров: тест располагается в
    `Application/<Aggregates>/Common/Filters/<Aggregates>FilterValidatorTests.cs`
    и содержит хотя бы один `[Fact]` или `[Theory]` именно в этом файле.

33. `AggregateRoots_Should_HaveCommonFilterRecordsAndValidators_When_Declared` —
    каждый агрегат имеет в Application файл
    `<Aggregates>/Common/Filters/<Aggregates>Filter.cs`: `record`, реализующий
    `IFilter`, и соседний `<Aggregates>FilterValidator.cs` с `IValidator<Filter>`.
    Проверяются namespace и фактические объявления типов в этих файлах.

## Infrastructure

34. `RepositoryInterfaces_Should_HaveExactlyOneImplementation_When_Declared` —
    каждый интерфейс, наследующий `IRepository<,>` или `IReadRepository<>`,
    должен иметь ровно одну конкретную реализацию в Infrastructure.

35. `AggregateRoots_Should_HaveRegisteredRepositories_When_Declared` — каждый
    aggregate root должен иметь ровно один repository в корне своей
    `Persistence/Features/<AggregatePlural>/Write` feature и этот repository
    должен быть зарегистрирован в DI модуля.

36. `AggregateRoots_Should_HaveRegisteredReadPersistence_When_Declared` —
    наличие aggregate root требует зарегистрированного `<Module>ReadDbContext` в
    `Infrastructure/Persistence/Core` и полного набора компонентов чтения:
    `I<AggregatePlural>ReadRepository` в `Application/<AggregatePlural>/Abstractions`,
    `<Aggregate>ReadDbModel` в
    `Infrastructure/Persistence/Features/<AggregatePlural>/Read/DbModels` и
    `<AggregatePlural>ReadRepository` в корне той же Read feature. Модель должна
    входить в EF-модель read context, а repository — наследовать
    `EfReadRepository<,,>` с этим context и моделью, реализовывать Application-интерфейс
    и разрешаться через него из DI модуля.

37. `AggregateRoots_Should_HavePersistenceConfigurations_When_Declared` —
    каждый aggregate root должен иметь отдельную EF Core configuration в корне
    Write feature либо явную inline-конфигурацию соответствующей Identity
    persistence-модели. Итоговая EF-модель write DbContext должна содержать
    настроенный тип.

38. `RepositoryImplementations_Should_UsePluralAggregateNames_When_Declared` —
    каждый наследник `IRepository<,>` должен иметь ровно одну реализацию с
    именем `<AggregatePlural>Repository`, например `FactionsRepository`.

39. `ReadRepositoryImplementations_Should_UsePluralAggregateNames_When_Declared`
    — каждый наследник `IReadRepository<>` должен иметь ровно одну реализацию с
    именем `<AggregatePlural>ReadRepository`, например
    `FactionsReadRepository`.

40. `RepositoryImplementations_Should_ResideInWriteRoots_When_Declared` —
    реализация `IRepository<,>` должна находиться непосредственно в
    `Persistence/Features/<AggregatePlural>/Write`.

41. `ReadRepositoryImplementations_Should_ResideInReadRoots_When_Declared` —
    реализация `IReadRepository<>` должна находиться непосредственно в
    `Persistence/Features/<AggregatePlural>/Read`.

42. `ReadModelComponents_Should_MatchModelNames_When_Declared` — реализации
    `IReadModelMapper<,,>` и `IReadModelSorting<>` должны называться точно
    `<ReadModel>Mapper` и `<ReadModel>Sorting` соответственно.

43. `ReadModelComponents_Should_BeInternalSealedClasses_When_Declared` —
    реализации `IReadModelMapper<,,>` и `IReadModelSorting<>` должны быть
    верхнеуровневыми `internal sealed class`.

44. `ReadModelComponents_Should_ResideInMatchingApplicationSlices_When_Declared`
    — mapper и sorting для `Application/<AggregatePlural>/Read/<Slice>`
    находятся в `Persistence/Features/<AggregatePlural>/Read/<Slice>`.
    Для общей ReadModel из `Application/<AggregatePlural>/Common/ReadModels` используется
    `Persistence/Features/<AggregatePlural>/Read/Common`. Проверяются
    физические пути и namespace.

45. `ReadModelSorting_Should_ShareMapperDirectory_When_Declared` — sorting
    должен находиться в одной папке и namespace с mapper той же ReadModel;
    наличие sorting для одиночной модели не требуется.

46. `ReadDatabaseModels_Should_EndWithReadDbModel_When_Declared` — каждый
    наследник `ReadDbModel<>` или `AuditableReadDbModel<>` должен оканчиваться
    на `ReadDbModel`.

47. `ReadDatabaseModels_Should_ResideInAggregateReadDbModelsDirectories_When_Declared`
    — read database models должны находиться в
    `Persistence/Features/<AggregatePlural>/Read/DbModels`.

48. `ReadDatabaseModels_Should_MatchPersistedTableColumns_When_Declared` —
    таблицы read context должны соответствовать таблицам в EF-модели write context
    того же модуля. Наборы имён колонок, их CLR-типы после преобразования для
    хранения и nullable-признаки должны совпадать. Пропущенные и лишние колонки,
    а также shadow properties на стороне чтения запрещены: колонка представляется
    явным CLR-свойством ReadDbModel. Системные колонки PostgreSQL исключены
    из сравнения.

49. `AuditableEntityConfigurations_Should_ResideInAggregateWriteRoots_When_Declared`
    — наследники `AuditableEntityConfiguration<>` должны находиться
    непосредственно в `Persistence/Features/<AggregatePlural>/Write`.

50. `EntityTypeConfigurations_Should_ResideInAggregateWriteRoots_When_Declared`
    — реализации `IEntityTypeConfiguration<>` должны находиться непосредственно
    в `Persistence/Features/<AggregatePlural>/Write`.

51. `AuditableEntityConfigurations_Should_AvoidExplicitStoreObjectNames_When_Declared`
    — наследники `AuditableEntityConfiguration<>` не должны явно задавать имена
    таблиц, представлений и столбцов через `ToTable`, `ToView` или
    `HasColumnName`.

52. `EntityTypeConfigurations_Should_AvoidExplicitStoreObjectNames_When_Declared`
    — реализации `IEntityTypeConfiguration<>` подчиняются тому же запрету на
    явные имена таблиц, представлений и столбцов.

53. `ReadDatabaseContexts_Should_MatchModuleNamesAndResideInPersistenceCore_When_Declared`
    — наследник `ReadDbContext<>` называется `<Module>ReadDbContext` и находится
    непосредственно в `Persistence/Core`.

54. `WriteDatabaseContexts_Should_MatchModuleNamesAndResideInPersistenceCore_When_Declared`
    — наследник `WriteDbContext<>` называется `<Module>WriteDbContext` и
    находится непосредственно в `Persistence/Core`.

55. `MigrationsAndModelSnapshots_Should_ResideInPersistenceCoreMigrations_When_Declared`
    — EF Core migrations и model snapshots должны находиться в
    `Persistence/Core/Migrations`.

56. `RepositoryImplementations_Should_BeSealed_When_Declared` — каждый
    конкретный класс Infrastructure, реализующий `IRepository<,>` или
    `IReadRepository<>`, должен быть `sealed`.

57. `InfrastructureImplementations_Should_HaveMatchingIntegrationTestFiles_When_ApplicationInterfacesAreImplemented`
    — каждый конкретный класс Infrastructure, реализующий интерфейс из
    Application своего модуля, должен иметь отдельный integration-test файл.
    Путь повторяет относительный namespace и имя реализации.

58. `IntegrationTests_Should_CoverEveryApplicationInterfaceMethod_When_ImplementationExists`
    — для каждого метода реализуемого Application-интерфейса должен существовать
    integration-тест с префиксом `<ИмяМетода>_Should_`. Для перегрузок
    учитывается количество методов с одинаковым именем.

## Presentation

59. `EndpointGroups_Should_ResideInFeatureRootsAndMatchFeatureNames_When_Declared`
    — каждый конкретный `IEndpointGroup` должен находиться непосредственно в
    `Features/<AggregatePlural>`, называться `<AggregatePlural>Endpoints`, а его
    `Name` должен совпадать с `<AggregatePlural>`.

60. `AggregateRoots_Should_HaveEndpointGroups_When_Declared` — каждый
    aggregate root должен иметь ровно одну такую группу в
    `Presentation/Features/<AggregatePlural>` своего модуля.

61. `EndpointGroupMetadataProperties_Should_BeGetOnly_When_GroupIsDeclared` —
    свойства `Route`, `Name` и `ApiVersion` каждого `IEndpointGroup` должны
    предоставлять только getter.

62. `Endpoints_Should_ResideInFeatureSlicesUnderTheirGenericGroups_When_Declared`
    — каждый конкретный `IEndpoint<TGroup>` находится в `Read/<UseCase>`
    или `Write/<UseCase>` под корнем своего `TGroup`. Generic-параметр
    указывает на `IEndpointGroup` из корня этой фичи.
    `SignalRHubs_Should_FollowStreamingLayout_When_Declared` проверяет путь и
    namespace SignalR-хабов `Features/<Feature>/Streaming/<Stream>`.
    Клиентский интерфейс типизированного хаба живёт рядом с ним. Остальные
    типы потока группируются в `Requests/<Operation>` и `Notifications/<Event>`.

63. `Endpoints_Should_EndWithEndpoint_When_Declared` — каждый конкретный
    `IEndpoint` должен оканчиваться на `Endpoint`.

64. `MapperlyMappers_Should_EndWithMapper_When_Declared` — каждый mapper,
    объявленный через Mapperly, должен оканчиваться на `Mapper`.

65. `EndpointInputTypes_Should_EndWithRequest_When_Declared` — входной
    Presentation-контракт endpoint должен оканчиваться на `Request`.

66. `EndpointOutputTypes_Should_EndWithResponse_When_Declared` — выходной
    Presentation-контракт endpoint должен оканчиваться на `Response`.

67. `EndpointSliceParts_Should_ShareOneFeatureFolder_When_Declared` —
    `Endpoint`, его `Request`, `Response` и используемые `Mapper` должны
    находиться в одной feature-папке и одном namespace.

68. `CreatedAtRouteCalls_Should_UseEndpointNames_When_Declared` — каждый
    `CreatedAtRoute` должен передавать `routeName` строготипизированно через
    `new <Target>Endpoint().Name`.

69. `MediatorMessages_Should_BeCreatedBySliceMappers_When_EndpointSendsAMessage`
    — endpoint должен обращаться к Application через `IMediator`, а первым
    аргументом фактического `IMediator.SendAsync` или `IMediator.QueryAsync`
    должен быть непосредственный вызов mapper своего slice. Проверка не зависит
    от имени переменной mediator.

70. `Endpoints_Should_HaveMatchingFunctionalTestFiles_When_Declared` — каждый
    конкретный `IEndpoint` должен иметь functional-test файл в том же модуле.
    Путь повторяет относительный namespace и имя endpoint.

71. `EndpointMetadata_Should_FollowNamingConventions_When_EndpointIsDeclared` —
     `Route` endpoint и endpoint group состоит из английских lowercase
     kebab-case сегментов и параметров вида `{name}` или `{name:constraint}`;
     `Name` является одним английским PascalCase-идентификатором; `Summary`
     endpoint записывается на английском в sentence case с одиночными пробелами.

72. `EndpointsAndGroups_Should_BeSealed_When_Declared` — каждый конкретный
     `IEndpoint` и `IEndpointGroup` в сборках `.Presentation` должен быть
     `sealed`.

## Глобальные соглашения

73. `InvocationAndConstructorArguments_Should_BeNamed_When_Ambiguous` —
     аргументы `null`, `default`, `true` и `false`, а также все аргументы вызова
     с тремя и более аргументами в авторских C#-исходниках из `src` должны
     передаваться по имени параметра. Вызовы методов `System.String`, вызовы с
     `params`, `nameof`, EF migrations, `bin`, `obj` и `Generated` не проверяются.

74. `CurrentTimeAccess_Should_UseUtcSources_When_Declared` — текущее время в
    авторских C#-исходниках из `src` должно получаться через
    `TimeProvider.GetUtcNow()`. В явных конструкторах также разрешены
    `DateTime.UtcNow` и `DateTimeOffset.UtcNow` как часть жизненного цикла
    создаваемого объекта. `DateTime.Now`, `DateTime.Today`,
    `DateTimeOffset.Now` и `TimeProvider.GetLocalNow()` запрещены везде. EF
    migrations, `bin`, `obj` и `Generated` не проверяются.

75. `CancellationTokenSentinels_Should_NotBeUsed_When_Declared` — в авторских
    C#-исходниках из `src`, `tests` и `tools` запрещены
    `CancellationToken.None`, `default(CancellationToken)` и `default`, если его
    целевой тип — `CancellationToken`. В том числе токен нельзя объявлять как
    optional-параметр со значением `default`: вызывающий код должен передавать
    фактический токен явно.

76. `CancellationTokenParameters_Should_BeUsed_When_Declared` — объявленный в
     реализованном методе `CancellationToken` должен использоваться; иначе
     параметр нужно удалить. Overrides и реализации внешних интерфейсов не
     проверяются на использование, поскольку удалить параметр из их сигнатуры
     нельзя.

77. `CancellationTokens_Should_BeForwarded_When_Available` — если вызываемый
     метод объявляет параметр `CancellationToken`, а токен уже доступен в текущей
     области видимости, его нужно передать явно.

78. `CancellationTokens_Should_BeAvailable_When_CancellableOperationIsInvoked`
     — если в production-коде из `src` вызываемый метод поддерживает
     `CancellationToken`, но токен не передан и недоступен в текущей области
     видимости, текущий метод должен получить токен параметром. Токен
     последовательно прокидывается по цепочке вызовов от точки входа до
     отменяемой операции.

## Оформление тестов

79. `FactsAndTheories_Should_DeclareDisplayName_When_ATestIsDeclared` — каждый
     `[Fact]` и `[Theory]` во всех тестовых проектах должен содержать
     `DisplayName`, заданный строковым литералом.

80. `DisplayNames_Should_DescribeTestCondition_When_ATestIsDeclared` —
     `DisplayName` записывается на английском по схеме
     `<subject> should <behavior> when <condition>`. Часть после `when` должна
     соответствовать условию из имени тестового метода после `_When_`.

81. `TestMethods_Should_FollowNamingConvention_When_ATestIsDeclared` — имя
     каждого тестового метода должно соответствовать шаблону
     `MethodName_Should_DoSomething_When_Condition`.

82. `TestMethods_Should_FollowArrangeActAssert_When_ATestIsDeclared` — тест
     должен иметь block body, как минимум две логические секции, разделённые
     пустой строкой, и assertion в последней секции.

## Дополнительные архитектурные гарантии

83. `InfrastructureImplementations_Should_BeRegisteredForDomainOrApplicationAbstractions_When_Declared`
     — каждая реализация абстракции Domain или Application из Infrastructure
     должна присутствовать в итоговом `IServiceCollection` модуля.

84. `DatabaseContexts_Should_BeRegistered_When_Declared` — каждый конкретный
     `DbContext` должен присутствовать в итоговом `IServiceCollection` модуля.

85. `EndpointMappings_Should_DeclareAuthorizationIntent_When_Mapped` — каждый
     route endpoint должен явно вызвать `RequireAuthorization()` или
     `AllowAnonymous()`, либо наследовать такое решение от своей endpoint group.

86. `EndpointNames_Should_BeUnique_When_Mapped` — итоговые имена endpoint,
     включая явно заданные через `WithName`, должны быть уникальны.

87. `EndpointRoutes_Should_BeUnique_When_Mapped` — сочетание API version, HTTP
     method и полного route endpoint group + endpoint должно быть уникально.

88. `BlockingAsyncCalls_Should_NotBeUsed_When_ProductionCodeIsDeclared` — в
     production-коде запрещены блокирующие вызовы `Task.Wait()`, `Task.Result`
     и `GetAwaiter().GetResult()`.

89. `AsyncVoidCallables_Should_NotBeDeclared_When_ProductionCodeIsDeclared` —
     методы, local functions и lambdas в production-коде не должны быть
     `async void`.

90. `NullForgivingExpressions_Should_AvoidSuppressedNullValues_When_ProductionCodeIsDeclared`
     — во всех слоях production-кода запрещены `null!` и `default!`, если
     значение может быть `null`, включая аргументы, возвраты, инициализаторы
     и generic-параметры. Разрешена только EF-инициализация: присваивание
     комплексного VO собственному свойству с private setter в приватном
     конструкторе entity и инициализатор публичного auto-property `DbSet<T>`
     в `DbContext`. Обычные nullable-значения без `!` разрешены.

91. `NullForgivingExpressions_Should_DetectSuppressedNullValues_When_SourceExpressionsVary`
     — проверяет запрет подавления `null` и `default` и границы исключений
     для EF на тестовых фрагментах кода, включая скобки, приведения типов,
     generic-параметры, вложенные функции и коллекции.

92. `CommandValidators_Should_UseDomainFactories_When_DomainConstraintsAreDeclared`
     — command validator не должен повторять бизнес-инварианты через встроенные
     сравнения, диапазоны или произвольные предикаты FluentValidation; проверки
     должны делегироваться доменным фабрикам.

93. `EntityConfigurationLengthLimits_Should_ReferenceDomainConstants_When_Declared`
     — `HasMaxLength` в entity configuration должен ссылаться на публичную
     доменную константу `MaxLength`, а не дублировать числовое ограничение.

94. `ReadDatabaseModelAggregateForeignKeys_Should_HaveBidirectionalNavigations_When_Declared`
     — внешний ключ на aggregate read model из того же модуля требует nullable
     reference navigation у зависимой модели и collection navigation у главной.

95. `EndpointMappings_Should_NotRepeatGroupAuthorization_When_AuthorizationMatches`
     — endpoint не должен повторять тот же `RequireAuthorization` или
     `AllowAnonymous`, который уже объявлен его endpoint group.

96. `ConfigurationOptions_Should_HaveRegisteredValidatorsInExpectedLayer_When_Declared`
     — каждый конфигурационный `<Name>Options` с константой `SectionName`
     должен иметь зарегистрированный `<Name>OptionsValidator`, реализующий
     `IValidateOptions<TOptions>`. Для options-класса Infrastructure валидатор
     располагается в той же сборке, namespace и папке. Для options-класса
     Application валидатор располагается в Infrastructure того же модуля в
     `<Area>/Options/<Name>/`, с namespace `<Module>.Infrastructure.<Area>.Options.<Name>`.

97. `ConfigurationOptions_Should_UseValidateOnStart_When_Registered` — каждый
     конфигурационный options-класс должен регистрироваться через
     `AddOptions<TOptions>()` с последующим вызовом `ValidateOnStart()`.

98. `ConfigurationOptions_Should_ResideInDedicatedOptionsSubdirectories_When_Declared`
     — каждый конфигурационный `<Name>Options` должен располагаться в
     выделенной папке `Options/<Name>/`. Размещение валидатора относительно
     options-класса определяется правилом 96.

99. `TypeMembers_Should_FollowAgreedOrder_When_Declared` — в авторском коде
     `src`, `tests` и `tools` члены типов идут в порядке: константы, поля,
     конструкторы, финализаторы, события, свойства, индексаторы, методы,
     операторы, вложенные типы. Внутри группы сначала учитывается доступность:
     `public`, `internal`, `protected internal`, `protected`, `private protected`,
     `private`; затем `static` перед экземплярными членами, затем `readonly`
     перед изменяемыми полями. Статический конструктор идёт первым среди
     конструкторов, явные реализации интерфейсов — вместе с публичными членами.
     При равных ключах порядок свободный, сортировка по имени не требуется.
     Каждая часть `partial` проверяется отдельно; элементы enum не сортируются.
     Используется общий поиск исходников без `bin`, `obj`, `Generated` и
     `Migrations`. Проверка работает в тестах, не в `dotnet format`.
     При переносе инициализированных полей и свойств необходимо сохранять
     последовательность вычислений; зависимую инициализацию следует переносить
     в соответствующий конструктор.

## Пагинация и сортировка

100. `QueryValidators_Should_AttachMatchingChildValidators_When_QueryingParametersArePresent`
     — у Query должен быть validator, подключающий `PaginationParametersValidator`
     к свойству пагинации и `<ReadModel>SortingValidator` к свойству сортировки.
     ReadModel определяется по результату Query. Для обёртки с одним свойством
     `PaginationResult<T>` берётся тип элемента страницы. Sorting-validator должен
     наследовать `SortingParametersValidator`. Проверяется фактическое подключение
     дочерних validators, а не только наличие их классов.

## Применение маппинга и сортировки в read-репозиториях

101. `ReadRepositoryMethods_Should_ApplyModelSorting_When_ReturningCollections`
     — публичные экземплярные методы и явные реализации интерфейсов
     `IReadRepository<>` в Infrastructure, возвращающие коллекции read-моделей, должны
     применять `IReadModelSorting<TReadModel>` для типа элемента результата.
     Учитываются обычные коллекции, массивы, `IAsyncEnumerable<>`, результаты
     страничной и курсорной пагинации, обёртки `Task`, `ValueTask` и `Result`.
     Проверяется применение `ApplySorting` либо подходящего sorter через
     `GetPagedResultAsync` в цепочке возвращаемого результата: неиспользуемого
     вызова сортировки недостаточно.
     Коллекции идентификаторов репозитория не требуют read-model sorter.

102. `ReadModelSorting_Should_BeNonempty_When_DefaultSortingIsDeclared` —
     реализации `IReadModelSorting<>` должны задавать непустой `DefaultSorting`.
     Наличие `Id` и сортировка по нему не требуются. Уникальность итогового
     порядка этот архитектурный тест не доказывает; для стабильной пагинации
     её нужно обеспечивать подходящими полями конкретной модели и проверять
     интеграционными тестами.

103. `EfReadRepositoryMethods_Should_ApplyMatchingMappers_When_ReturningReadModels`
     — методы EF read-репозиториев, возвращающие ReadModel либо коллекцию,
     должны применять соответствующий `IReadModelMapper<TId, TReadDbModel, TReadModel>`
     через `ProjectTo`, `GetByIdAsync` или `GetPagedResultAsync`.
     Проверяется совпадение всех трёх типов с репозиторием и его результатом,
     а также использование маппинга в цепочке возвращаемого значения.
     Это требование к проекциям EF read-репозиториев, а не ко всем ReadModel
     приложения независимо от способа их создания.
     Проекции идентификаторов репозитория не требуют read-model mapper.

## Поиск через ILIKE

104. `ILikeCalls_Should_UseNamedSubstringArguments_When_Declared` — вызовы
     `ILIKE` должны использовать именованные аргументы `matchExpression`
     и `pattern`, а шаблон поиска — форму `$"%{value.Trim()}%"`.

105. `ILikeCalls_Should_NotUseExplicitNullGuards_When_Declared` — перед `ILIKE`
     не должно быть избыточной явной проверки `matchExpression` на null;
     используется обработка null в SQL.

## Согласованность входа и результата пагинации

106. `ReadRepositories_Should_PairPaginationParametersAndResults_When_MethodsAreDeclared`
     — в контрактах read-репозиториев и их реализациях метод принимает
     `PaginationParameters` тогда и только тогда, когда возвращает
     `PaginationResult<T>`. Проверяются публичные экземплярные методы и явные
     реализации интерфейсов; обёртки `Task`, `ValueTask` и `Result` раскрываются.
     Mapper-методы в этот охват не входят. Наличие `SortingParameters`
     проверяется диагностикой `PAPPLICATION021`.

107. `Queries_Should_PairPaginationParametersAndResults_When_Declared` —
     Query содержит свойство `PaginationParameters` тогда и только тогда,
     когда результат её `IQuery<TResult>` содержит `PaginationResult<T>` напрямую
     или как единственное свойство страницы в `IReadModel`. Обёртка `Result`
     раскрывается. Связь с `SortingParameters` проверяется диагностикой `PAPPLICATION022`.

108. `QueryHandlers_Should_PairQueryPaginationParametersAndResults_When_Declared`
     — у `IQueryHandler<TQuery, TResult>` наличие `PaginationParameters`
     во входной Query должно соответствовать странице в результате handler
     по тем же правилам, с раскрытием технических обёрток.

109. `Endpoints_Should_PairPaginationParametersAndResponses_When_Mapped` —
     наличие `PaginationParameters` у обработчика, зарегистрированного через
     `EndpointMapBuilder`, должно совпадать с декларацией пагинированного
     ответа в `Produces` и передачей такого ответа в `TypedResults.Ok`.
     `PaginationResult<TResponse>` может быть самим ответом или единственным
     публичным свойством страницы внутри ответа.
     Проверяется каждая регистрация маршрута. Это позволяет проверять текущие
     endpoints с возвращаемым типом `Task<IResult>`, не раскрывающим HTTP body.
