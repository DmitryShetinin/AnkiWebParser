
# AnkiWebParser

## О проекте

**AnkiWebParser** — веб-приложение для упрощения изучения английской лексики с помощью Anki. Оно позволяет автоматически получать данные из словаря Merriam-Webster и преобразовывать их в структурированные карточки для изучения новых слов.

Приложение собирает определения и дополнительную лингвистическую информацию о словах, а также позволяет настраивать содержимое генерируемых карточек под предпочтения пользователя.

### Основные возможности

- **Поиск слов** — получение словарных статей из Merriam-Webster.
- **Автоматическая генерация карточек** — создание карточек с определениями, частями речи, примерами употребления, синонимами, антонимами и родственными словами.
- **Персонализация карточек** — настройка количества дополнительной информации, включаемой в карточки.
- **Аутентификация пользователей** — регистрация и авторизация через отдельный сервис [AuthenticationService](https://github.com/DmitryShetinin/AuthService).
- **Кэширование** — сохранение результатов поиска для сокращения количества повторных запросов к внешнему API.

### Для кого предназначено

Приложение предназначено для изучающих английский язык, которые используют Anki для пополнения словарного запаса и хотят упростить процесс создания подробных карточек.

Особенно полезно тем, кто предпочитает изучать слова в контексте, используя определения, примеры употребления, синонимы и другую лингвистическую информацию.




## Жизненный цикл слова

![Жизненный цикл карточки](docs/images/lifecycle.png)

### 1. Клиент отправляет запрос
Пользователь вводит английское слово, которое хочет изучить. Клиент отправляет HTTP-запрос на сервер.

### 2. WordsController принимает запрос
Контроллер отвечает за HTTP-взаимодействие: принимает запрос, проверяет корректность входных данных и передаёт управление соответствующему обработчику.

### 3. SearchWordsHandler координирует обработку
Это сценарий использования (Use Case), который управляет процессом поиска слова. Он получает настройки словаря для текущего пользователя и передаёт их дальше вместе с запросом.

### 4. Dictionary Settings Provider получает настройки пользователя
Компонент определяет настройки, применимые к текущему запросу. Например, сколько синонимов, антонимов и примеров нужно включить в итоговые карточки.
Если пользователь не авторизован, используются настройки по умолчанию.

### 5. WordService получает словарные данные
Это основной компонент обработки словарных данн
Сначала он проверяет наличие результата в кэше. Если данные уже сохранены, они извлекаются оттуда. Если нет — выполняется запрос к внешнему Merriam-Webster API, а полученный результат сохраняется в кэше.

### 6. Dictionary Parser преобразует ответ словаря
Ответ внешнего API преобразуется во внутреннюю модель приложения — `WordEntry`.
Таким образом, дальнейшая обработка работает с собственными моделями, а не с форматом ответа внешнего API.

### 7. ToCards формирует карточки
Внутренняя модель слова преобразуется в коллекцию `Card`. Каждая карточка содержит информацию об отдельном значении слова.

### 8. Применение пользовательских настроек
Полученные карточки адаптируются под настройки пользователя: ограничивается количество синонимов, антонимов, примеров и других дополнительных данных.

### 9. Клиент получает результат
Сервер возвращает готовую коллекцию карточек, которую пользователь может использовать для изучения английского языка.


## Архитектура приложения
![Архитектура AnkiWebParser](docs/images/architecture.png)


## Cхема базы данны
![Cхема базы данны](docs/images/db_schema.png)

AnkiWebParser построен на основе микросервисного подхода и состоит из двух независимых backend-сервисов: **AnkiWebParser** и **AuthenticationService**.

**AuthenticationService** отвечает за регистрацию и авторизацию пользователей, управление учётными записями и выдачу JWT-токенов. Для хранения данных пользователей используется отдельная база данных.

**AnkiWebParser** реализует основную функциональность приложения: поиск и обработку словарных данных, генерацию карточек, управление колодами, пользовательскими настройками и процессом изучения слов с использованием алгоритма FSRS. Для хранения данных приложения используется собственная база данных. Получение словарной информации осуществляется через внешний Merriam-Webster API.

Внутренняя архитектура AnkiWebParser разделена на три основных слоя:

- **Application** — содержит сценарии использования приложения, обработчики запросов, DTO и абстракции для взаимодействия с внешними зависимостями.
- **Core** — содержит доменные модели, основные сущности и бизнес-правила приложения.
- **Infrastructure** — содержит технические реализации абстракций, взаимодействие с базой данных и внешними сервисами, а также механизмы парсинга словарных данных и планирования повторений.

Такое разделение позволяет изолировать бизнес-логику от инфраструктурных деталей и упрощает развитие отдельных компонентов системы.



## Технологичский стек
<div align="left">
  <img src="https://skillicons.dev/icons?i=cs,dotnet,postgres,redis,docker,kubernetes,linux,git" height="40" alt="Tech stack" />
</div>

## Ключевые особенности реализации

- **JWT-аутентификация** — аутентификация пользователей через отдельный микросервис [AuthenticationService](https://github.com/DmitryShetinin/AuthService).
- **Интеграция со словарём** — получение и обработка словарных данных через Merriam-Webster API.
- **Кэширование словарных данных** — сокращение количества повторных запросов к внешнему API.
- **Пользовательские настройки словаря** — индивидуальная настройка количества синонимов, антонимов, связанных слов и примеров.
- **Хранение данных** — сохранение профилей пользователей, карточек, колод и прогресса обучения с помощью Entity Framework Core и PostgreSQL.
- **Интервальное повторение** — реализация алгоритма FSRS для планирования повторения карточек с учётом прогресса пользователя.
- **Управление коллекциями** — создание колод, импорт карточек и выбор значений слов для изучения.
- **История повторений** — отслеживание учебной активности и истории повторения карточек.

## Структура проекта
```
AnkiWebParser/src on 🌱 task-15-fsrs-account-progress [✘!?]
❯ tree
.
├── Application
│   ├── Abstractions
│   │   ├── ICurrentUserService.cs
│   │   ├── IDeckRepository.cs
│   │   ├── IDictionaryParser.cs
│   │   ├── IDictionarySettingsProvider.cs
│   │   ├── IFsrsScheduler.cs
│   │   ├── IMerriamTextFormatter.cs
│   │   ├── IProfileRepository.cs
│   │   ├── ISavedCardRepository.cs
│   │   ├── IStudyRepository.cs
│   │   ├── IUnitOfWork.cs
│   │   ├── IUserIdentityRepository.cs
│   │   └── IWordService.cs
│   ├── Application.csproj
│   ├── bin
│   │   └── Debug
│   │       └── net10.0
│   │           ├── Application.deps.json
│   │           ├── Application.dll
│   │           ├── Application.pdb
│   │           ├── Core.dll
│   │           └── Core.pdb
│   ├── DependencyInjection
│   │   └── ApplicationExtensions.cs
│   ├── Features
│   │   ├── Collection
│   │   │   ├── CollectionCardDto.cs
│   │   │   ├── CreateDeckHandler.cs
│   │   │   ├── DeckDto.cs
│   │   │   ├── GetCollectionHandler.cs
│   │   │   ├── GetDecksHandler.cs
│   │   │   ├── ImportCollectionHandler.cs
│   │   │   └── SetMeaningSelectionHandler.cs
│   │   ├── DTOs.cs
│   │   ├── IDictionaryService.cs
│   │   ├── Merriam
│   │   │   ├── Request
│   │   │   └── Response
│   │   │       └── MerriamResponse.cs
│   │   ├── SettingsUser
│   │   │   ├── DictionarySettings
│   │   │   │   ├── CurrentRequestDictionarySettingsProvider.cs
│   │   │   │   └── DictionarySettingsHandler.cs
│   │   │   ├── GetProfile
│   │   │   │   ├── GetProfileHandler.cs
│   │   │   │   ├── GetProfileQuery.cs
│   │   │   │   └── ProfileSettingsResponse.cs
│   │   │   └── UpdateProfile
│   │   │       ├── UpdateProfileCommand.cs
│   │   │       └── UpdateProfileHandler.cs
│   │   ├── Study
│   │   │   ├── GetDueCardsHandler.cs
│   │   │   ├── GetReviewHistoryHandler.cs
│   │   │   ├── ReviewCardHandler.cs
│   │   │   ├── SchedulerSettingsDto.cs
│   │   │   ├── SchedulerSettingsHandler.cs
│   │   │   └── StudyCardDto.cs
│   │   └── Words
│   │       └── SearchWordsHandler.cs
│   ├── IDictionaryService.cs
│   ├── IMerriamDictionaryClient.cs
│
├── Core
│   ├── Core.csproj
│   ├── Extensions
│   │   └── WordEntryExtensions.cs
│   ├── Models
│      ├── Card.cs
│      ├── Collection
│      │   ├── CardProgress.cs
│      │   ├── CardReviewHistory.cs
│      │   ├── DeckCard.cs
│      │   └── SavedCard.cs
│      ├── Deck.cs
│      ├── Meaning.cs
│      ├── PartOfSpeechEntry.cs
│      ├── Profile
│      │   ├── AccountSettings.cs
│      │   ├── AppearanceSettings.cs
│      │   ├── DictionarySettings.cs
│      │   └── Profile.cs
│      ├── User
│      │   ├── SchedulerSettings.cs
│      │   └── User.cs
│      └── WordEntry.cs
│   
└── Infrastructure
    ├── DependencyInjection
    │   ├── DictionaryExtensions.cs
    │   ├── InfrastructureExtensions.cs
    │   ├── PersistenceExtensions.cs
    │   └── RepositoriesExtensions.cs
    ├── Dictionary
    │   ├── Merriam
    │   │   ├── MerriamDictionaryClient.cs
    │   │   ├── MerriamDictionaryService.cs
    │   │   ├── MerriamParser.cs
    │   │   └── MerriamTextFormatter.cs
    │   ├── Options
    │   │   └── DictionaryOptions.cs
    │   └── WordService.cs
    ├── Infrastructure.csproj
    │
    │
    ├── Persistence
    │   ├── AppDbContext.cs
    │   ├── Configurations
    │   │   ├── CardProgressConfiguration.cs
    │   │   ├── CardReviewHistoryConfiguration.cs
    │   │   ├── DeckCardConfiguration.cs
    │   │   ├── DeckConfiguration.cs
    │   │   ├── ProfileConfiguration.cs
    │   │   ├── SavedCardConfiguration.cs
    │   │   ├── SchedulerSettingsConfiguration.cs
    │   │   └── UserConfiguration.cs
    │   ├── Migrations
    │   │   ├── 20260823060008_AddProfile.cs
    │   │   ├── 20260823060008_AddProfile.Designer.cs
    │   │   ├── 20260823164037_AddUsers.cs
    │   │   ├── 20260823164037_AddUsers.Designer.cs
    │   │   ├── 20260824085354_UpdateRegestationLogic.cs
    │   │   ├── 20260824085354_UpdateRegestationLogic.Designer.cs
    │   │   ├── 20260825220611_AddSavedCards.cs
    │   │   ├── 20260825220611_AddSavedCards.Designer.cs
    │   │   ├── 20261126084717_AddDecksAndCardOwnership.cs
    │   │   ├── 20261126084717_AddDecksAndCardOwnership.Designer.cs
    │   │   ├── 20261126091301_SeedExistingCardsIntoDefaultDeck.cs
    │   │   ├── 20261126091301_SeedExistingCardsIntoDefaultDeck.Designer.cs
    │   │   ├── 20261127173255_AddAnkiSettingsToProfile.cs
    │   │   ├── 20261127173255_AddAnkiSettingsToProfile.Designer.cs
    │   │   ├── 20261129120000_AddMeaningStudySelection.cs
    │   │   ├── 20261129120000_AddMeaningStudySelection.Designer.cs
    │   │   ├── 20261129130000_SelectOnlyMainMeaningByDefault.cs
    │   │   ├── 20261129130000_SelectOnlyMainMeaningByDefault.Designer.cs
    │   │   ├── 20261205120000_AddFsrsStudyProgress.cs
    │   │   ├── 20261205120000_AddFsrsStudyProgress.Designer.cs
    │   │   ├── 20261209123724_FixPendingModelChanges.cs
    │   │   ├── 20261209123724_FixPendingModelChanges.Designer.cs
    │   │   ├── 20261209142028_FixPendingModelChanges2.cs
    │   │   ├── 20261209142028_FixPendingModelChanges2.Designer.cs
    │   │   └── AppDbContextModelSnapshot.cs
    │   ├── Options
    │   │   └── DatabaseOptions.cs
    │   └── UnitOfWork.cs
    ├── Repositories
    │   ├── DeckRepository.cs
    │   ├── ProfileRepository.cs
    │   ├── SavedCardRepository.cs
    │   ├── StudyRepository.cs
    │   └── UserIdentityRepository.cs
    ├── Security
    └── Study
        └── FsrsSchedulingService.cs

```



## Демонстрация работы приложения
[▶ Смотреть демонстрацию приложения](docs/demo/demo.mp4)


 



## Возможные направления дальнейшего развития AnkiWebParser

- **AI-powered Definitions** — генерация дополнительных объяснений и определений слов с учётом уровня владения английским языком.
- **AI-generated Examples** — создание контекстных примеров употребления слов с учётом интересов и уровня пользователя.
- **Personalized Learning Recommendations** — рекомендации по изучению слов на основе истории повторений и результатов обучения.
- **Расширенная статистика обучения** — визуализация прогресса пользователя, истории повторений и динамики изучения слов.
- **Улучшение системы интервальных повторений** — расширение настроек FSRS и возможностей управления процессом обучения.
- **Импорт и экспорт колод** — поддержка дополнительных форматов для переноса карточек между приложениями.
- **Дополнительные источники словарных данных** — интеграция с другими словарями и расширение доступной лингвистической информации.
- **Расширение персонализации** — дополнительные настройки генерации карточек и интерфейса приложения.
