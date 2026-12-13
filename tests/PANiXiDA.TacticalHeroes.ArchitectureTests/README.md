# Архитектурные тесты

Проект содержит автоматические ограничения на зависимости между слоями и
модулями, устройство доменной модели, соглашения Application, Infrastructure и
Presentation, а также единый формат тестов.

При сборке `PANiXiDA.Core.ArchitectureTests` автоматически добавляет 14 проверок
профиля `Modular`. Ниже перечислены правила, реализованные в этом репозитории.

Запуск из корня репозитория:

```powershell
dotnet test --project tests/PANiXiDA.TacticalHeroes.ArchitectureTests/PANiXiDA.TacticalHeroes.ArchitectureTests.csproj
```

## Domain

1. `DomainTypes_Should_HaveMatchingUnitTestFiles_When_DomainTypesAreDeclared` —
    каждый aggregate root, entity, value object, strongly typed ID и
    `Enumeration<>` должен иметь отдельный файл unit-тестов. Путь файла повторяет
    модуль, относительный namespace и имя доменного типа.

2. `DomainUnitTests_Should_CoverEveryAccessibleMethod_When_DomainMethodsAreDeclared`
    — для каждого публичного, internal или protected internal доменного метода
    должен существовать тестовый метод с префиксом
    `<ИмяМетода>_Should_`. Для перегрузок требуется соответствующее количество
    тестовых методов.

3. `ExternalStronglyTypedIds_Should_HaveAnOwnerInAnotherModule_When_Declared` —
    strongly typed ID для межмодульной ссылки должен указывать на существующий
    aggregate root или entity в другом Domain-модуле. Например,
    `FileManager.Domain.Users.UserId` ссылается на `User` из Identity.Domain.

## Application

4. `UseCaseParticipants_Should_FollowRoleSuffixes_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет суффиксы handler и validator для сценариев с абстрактными или
    открытыми generic-типами либо участниками из других модулей.

5. `UseCaseParts_Should_ShareOneFeatureFolder_When_AbstractOrOpenTypesOrOtherModulesAreInvolved`
    — проверяет число, имена и совместное размещение handler и validator для
    сценариев с абстрактными или открытыми generic-типами либо участниками из
    других модулей.

6. `Abstractions_Should_MatchSourceFiles_When_DeclaredInDomainOrApplication` —
    в Domain папки и namespace `Abstractions` содержат только абстракции
    с соответствующими файлами. В Domain и Application каждый исходный файл
    в `Abstractions` должен соответствовать объявлению в этом namespace.

7. `ApplicationHandlers_Should_HaveMatchingUnitTestFiles_When_HandlersAreDeclared`
    — каждый конкретный `ICommandHandler<,>`, `IQueryHandler<,>` или
    `IEventHandler<>` в Application должен иметь отдельный файл unit-тестов.
    Путь файла повторяет модуль, относительный namespace и имя handler.

8. `ApplicationHandlerUnitTests_Should_CoverEveryHandlerMethod_When_HandlersAreDeclared`
    — для каждого метода реализуемого handler-контракта должен существовать
    тестовый метод с префиксом `<ИмяМетода>_Should_`. Для перегрузок учитывается
    количество методов с одинаковым именем.

9. `ApplicationValidators_Should_HaveMatchingUnitTestFiles_When_ValidatorsAreDeclared`
    — каждая конкретная реализация `IValidator<T>` в Application должна иметь
    отдельный непустой файл unit-тестов по пути, соответствующему её модулю,
    namespace и имени. Это включает валидаторы фильтров: тест располагается в
    `Application/<Aggregates>/Common/Filters/<Aggregates>FilterValidatorTests.cs`
    и содержит хотя бы один `[Fact]` или `[Theory]` именно в этом файле.

## Infrastructure

10. `RepositoryContracts_Should_BeVisibleToInfrastructure_When_ModulesAreDiscovered`
    — набор проектов Infrastructure соответствует обнаруженным модулям.
    Компилятору каждого проекта доступны сборки Domain и Application своего
    модуля и все их интерфейсы репозиториев. Во всём решении есть хотя бы
    один такой интерфейс.

11. `AggregateRoots_Should_HaveRegisteredRepositories_When_Declared` — каждый
    aggregate root должен иметь ровно один repository в корне своей
    `Persistence/Features/<AggregatePlural>/Write` feature и этот repository
    должен быть зарегистрирован в DI модуля.

12. `AggregateRoots_Should_HaveRegisteredReadPersistence_When_Declared` —
    наличие aggregate root требует зарегистрированного `<Module>ReadDbContext` в
    `Infrastructure/Persistence/Core` и полного набора компонентов чтения:
    `I<AggregatePlural>ReadRepository` в `Application/<AggregatePlural>/Abstractions`,
    `<Aggregate>ReadDbModel` в
    `Infrastructure/Persistence/Features/<AggregatePlural>/Read/DbModels` и
    `<AggregatePlural>ReadRepository` в корне той же Read feature. Модель должна
    входить в EF-модель read context, а repository — наследовать
    `EfReadRepository<,,>` с этим context и моделью, реализовывать Application-интерфейс
    и разрешаться через него из DI модуля.

13. `AggregateRoots_Should_HavePersistenceConfigurations_When_Declared` —
    каждый aggregate root должен иметь отдельную EF Core configuration в корне
    Write feature либо явную inline-конфигурацию соответствующей Identity
    persistence-модели. Итоговая EF-модель write DbContext должна содержать
    настроенный тип.

14. `PersistenceTypes_Should_HaveSourceDeclarations_When_InfrastructureIsScanned`
    — в Infrastructure есть реализации read- и write-репозиториев, mapper и
    sorting, модели чтения БД, EF-конфигурации (в том числе аудируемые),
    read- и write-контексты. У каждого типа есть исходное объявление
    в проекте за пределами `Migrations`.

15. `MigrationsOrSnapshots_Should_HaveSourceDeclarations_When_InfrastructureIsScanned`
    — набор миграций и снимков модели непуст. Для каждого типа найден
    исходный файл в проекте.

16. `ReadModelComponents_Should_MatchApplicationSourcePaths_When_Declared`
    — для каждого mapper и sorting в проекте Application того же модуля
    найдена соответствующая ReadModel. Физический путь
    `<Feature>/Read/<UseCase>` определяет feature и сценарий компонента.
    Для `<Feature>/Common/ReadModels` используется общий сценарий `Common`.

17. `ReadDatabaseModels_Should_MatchPersistedTableColumns_When_Declared` —
    таблицы read context должны соответствовать таблицам в EF-модели write context
    того же модуля. Наборы имён колонок, их CLR-типы после преобразования для
    хранения и nullable-признаки должны совпадать. Пропущенные и лишние колонки,
    а также shadow properties на стороне чтения запрещены: колонка представляется
    явным CLR-свойством ReadDbModel. Системные колонки PostgreSQL исключены
    из сравнения.

18. `InfrastructureImplementations_Should_HaveMatchingIntegrationTestFiles_When_ApplicationInterfacesAreImplemented`
    — каждый конкретный класс Infrastructure, реализующий интерфейс из
    Application своего модуля, должен иметь отдельный integration-test файл.
    Путь повторяет относительный namespace и имя реализации.

19. `IntegrationTests_Should_CoverEveryApplicationInterfaceMethod_When_ImplementationExists`
    — для каждого метода реализуемого Application-интерфейса должен существовать
    integration-тест с префиксом `<ИмяМетода>_Should_`. Для перегрузок
    учитывается количество методов с одинаковым именем.

## Presentation

20. `AggregateRoots_Should_HaveEndpointGroups_When_Declared` — каждый
    aggregate root должен иметь ровно одну такую группу в
    `Presentation/Features/<AggregatePlural>` своего модуля.

21. `SignalRHubs_Should_FollowStreamingLayout_When_Declared` — проверяет путь и
    namespace SignalR-хабов `Features/<Feature>/Streaming/<Stream>`.
    Клиентский интерфейс типизированного хаба живёт рядом с ним. Остальные
    типы потока группируются в `Requests/<Operation>` и `Notifications/<Event>`.

22. `Endpoints_Should_HaveMatchingFunctionalTestFiles_When_Declared` — каждый
    конкретный `IEndpoint` должен иметь functional-test файл в том же модуле.
    Путь повторяет относительный namespace и имя endpoint.

## Глобальные соглашения

23. `CancellationTokens_Should_BeAvailable_When_CancellableOperationIsInvoked`
     — если в production-коде из `src` вызываемый метод поддерживает
     `CancellationToken`, но токен не передан и недоступен в текущей области
     видимости, текущий метод должен получить токен параметром. Токен
     последовательно прокидывается по цепочке вызовов от точки входа до
     отменяемой операции.

## Оформление тестов

24. `FactsAndTheories_Should_DeclareDisplayName_When_ATestIsDeclared` — каждый
     `[Fact]` и `[Theory]` во всех тестовых проектах должен содержать
     `DisplayName`, заданный строковым литералом.

25. `DisplayNames_Should_DescribeTestCondition_When_ATestIsDeclared` —
     `DisplayName` записывается на английском по схеме
     `<subject> should <behavior> when <condition>`. Часть после `when` должна
     соответствовать условию из имени тестового метода после `_When_`.

26. `TestMethods_Should_FollowNamingConvention_When_ATestIsDeclared` — имя
     каждого тестового метода должно соответствовать шаблону
     `MethodName_Should_DoSomething_When_Condition`.

27. `TestMethods_Should_FollowArrangeActAssert_When_ATestIsDeclared` — тест
     должен иметь block body, как минимум две логические секции, разделённые
     пустой строкой, и assertion в последней секции.

## Дополнительные архитектурные гарантии

28. `InfrastructureImplementations_Should_BeRegisteredForDomainOrApplicationAbstractions_When_Declared`
     — каждая реализация абстракции Domain или Application из Infrastructure
     должна присутствовать в итоговом `IServiceCollection` модуля.

29. `DatabaseContexts_Should_BeRegistered_When_Declared` — каждый конкретный
     `DbContext` должен присутствовать в итоговом `IServiceCollection` модуля.

30. `EndpointMappings_Should_DeclareAuthorizationIntent_When_Mapped` — каждый
     route endpoint должен явно вызвать `RequireAuthorization()` или
     `AllowAnonymous()`, либо наследовать такое решение от своей endpoint group.

31. `EndpointNames_Should_BeUnique_When_Mapped` — итоговые имена endpoint,
     включая явно заданные через `WithName`, должны быть уникальны.

32. `EndpointRoutes_Should_BeUnique_When_Mapped` — сочетание API version, HTTP
     method и полного route endpoint group + endpoint должно быть уникально.

33. `BlockingAsyncCalls_Should_NotBeUsed_When_ProductionCodeIsDeclared` — в
     production-коде запрещены блокирующие вызовы `Task.Wait()`, `Task.Result`
     и `GetAwaiter().GetResult()`.

34. `AsyncVoidCallables_Should_NotBeDeclared_When_ProductionCodeIsDeclared` —
     методы, local functions и lambdas в production-коде не должны быть
     `async void`.

35. `NullForgivingExpressions_Should_AvoidSuppressedNullValues_When_ProductionCodeIsDeclared`
     — во всех слоях production-кода запрещены `null!` и `default!`, если
     значение может быть `null`, включая аргументы, возвраты, инициализаторы
     и generic-параметры. Разрешена только EF-инициализация: присваивание
     комплексного VO собственному свойству с private setter в приватном
     конструкторе entity и инициализатор публичного auto-property `DbSet<T>`
     в `DbContext`. Обычные nullable-значения без `!` разрешены.

36. `NullForgivingExpressions_Should_DetectSuppressedNullValues_When_SourceExpressionsVary`
     — проверяет запрет подавления `null` и `default` и границы исключений
     для EF на тестовых фрагментах кода, включая скобки, приведения типов,
     generic-параметры, вложенные функции и коллекции.

37. `CommandValidators_Should_UseDomainFactories_When_DomainConstraintsAreDeclared`
     — command validator не должен повторять бизнес-инварианты через встроенные
     сравнения, диапазоны или произвольные предикаты FluentValidation; проверки
     должны делегироваться доменным фабрикам.

38. `ReadDatabaseModels_Should_HaveBidirectionalNavigations_When_ReflectionExposesAdditionalProperties`
    — для моделей со статическими, индексируемыми или скрытыми одноимёнными
    свойствами проверяются внешние ключи на агрегаты своего модуля, nullable
    navigation у зависимой модели и обратная коллекция у главной.

39. `EndpointMappings_Should_NotRepeatGroupAuthorization_When_AuthorizationMatches`
     — endpoint не должен повторять тот же `RequireAuthorization` или
     `AllowAnonymous`, который уже объявлен его endpoint group.

40. `ConfigurationOptions_Should_HaveRegisteredValidatorsInExpectedLayer_When_Declared`
     — каждый конфигурационный `<Name>Options` с константой `SectionName`
     должен иметь зарегистрированный `<Name>OptionsValidator`, реализующий
     `IValidateOptions<TOptions>`. Для options-класса Infrastructure валидатор
     располагается в той же сборке, namespace и папке. Для options-класса
     Application валидатор располагается в Infrastructure того же модуля в
     `<Area>/Options/<Name>/`, с namespace `<Module>.Infrastructure.<Area>.Options.<Name>`.

41. `ConfigurationOptions_Should_UseValidateOnStart_When_Registered` — каждый
     конфигурационный options-класс должен регистрироваться через
     `AddOptions<TOptions>()` с последующим вызовом `ValidateOnStart()`.

42. `ConfigurationOptions_Should_ResideInDedicatedOptionsSubdirectories_When_Declared`
     — каждый конфигурационный `<Name>Options` должен располагаться в
     выделенной папке `Options/<Name>/`. Размещение валидатора относительно
     options-класса определяется правилом 40.

43. `TypeMembers_Should_FollowAgreedOrder_When_Declared` — в авторском коде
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

44. `QueryValidators_Should_AttachMatchingChildValidators_When_QueryingParametersArePresent`
     — у Query должен быть validator, подключающий `PaginationParametersValidator`
     к свойству пагинации и `<ReadModel>SortingValidator` к свойству сортировки.
     ReadModel определяется по результату Query. Для обёртки с одним свойством
     `PaginationResult<T>` берётся тип элемента страницы. Sorting-validator должен
     наследовать `SortingParametersValidator`. Проверяется фактическое подключение
     дочерних validators, а не только наличие их классов.

## Применение маппинга и сортировки в read-репозиториях

45. `ReadRepositoryMethods_Should_ReturnSortingCallChain_When_ReturningCollections`
    — найдены методы read-репозиториев, возвращающие коллекции ReadModel.
    Каждое возвращаемое выражение должно проходить через `ApplySorting` или
    `GetPagedResultAsync`, в том числе при возврате пустой коллекции.

46. `ReadModelSorting_Should_BeNonempty_When_DefaultSortingIsDeclared` —
     реализации `IReadModelSorting<>` должны задавать непустой `DefaultSorting`.
     Наличие `Id` и сортировка по нему не требуются. Уникальность итогового
     порядка этот архитектурный тест не доказывает; для стабильной пагинации
     её нужно обеспечивать подходящими полями конкретной модели и проверять
     интеграционными тестами.

47. `EfReadRepositoryMethods_Should_ReturnMappingCallChain_When_ReturningReadModels`
    — найдены методы EF read-репозиториев, возвращающие ReadModel или
    коллекцию таких моделей. Каждое возвращаемое выражение должно проходить
    через `ProjectTo`, `GetByIdAsync` или `GetPagedResultAsync`.
    Требование распространяется и на методы с nullable-результатом.

## Согласованность входа и результата пагинации

48. `ReadRepositories_Should_PairPaginationParametersAndResults_When_MethodsAreDeclared`
     — в контрактах read-репозиториев и их реализациях метод принимает
     `PaginationParameters` тогда и только тогда, когда возвращает
     `PaginationResult<T>`. Проверяются публичные экземплярные методы и явные
     реализации интерфейсов; обёртки `Task`, `ValueTask` и `Result` раскрываются.
     Mapper-методы в этот охват не входят.

49. `Queries_Should_PairPaginationParametersAndResults_When_Declared` —
     Query содержит свойство `PaginationParameters` тогда и только тогда,
     когда результат её `IQuery<TResult>` содержит `PaginationResult<T>` напрямую
     или как единственное свойство страницы в `IReadModel`. Обёртка `Result`
     раскрывается.

50. `QueryHandlers_Should_PairQueryPaginationParametersAndResults_When_Declared`
     — у `IQueryHandler<TQuery, TResult>` наличие `PaginationParameters`
     во входной Query должно соответствовать странице в результате handler
     по тем же правилам, с раскрытием технических обёрток.

51. `Endpoints_Should_PairPaginationParametersAndResponses_When_Mapped` —
     наличие `PaginationParameters` у обработчика, зарегистрированного через
     `EndpointMapBuilder`, должно совпадать с декларацией пагинированного
     ответа в `Produces` и передачей такого ответа в `TypedResults.Ok`.
     `PaginationResult<TResponse>` может быть самим ответом или единственным
     публичным свойством страницы внутри ответа.
     Проверяется каждая регистрация маршрута. Это позволяет проверять текущие
     endpoints с возвращаемым типом `Task<IResult>`, не раскрывающим HTTP body.
