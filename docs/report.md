---
title: "Bison Project Report"
subtitle: "ITU BDSA 2026 Group 19"
author:
  - "Yunus Sammi Nielsen - yuni@itu.dk - HamDerY2"
  - "Johannes Christian Eriksen Lauterbach - chjl@itu.dk - Johannes704"
  - "Jonas Pløhn - jplo@itu.dk - DrJOnez"
  - "Linus Jeppe Legarth Sandorff Schmidt - lijs@itu.dk - linus493"
  - "Katharina Kanthanulit Andersen - katha@itu.dk - kathaaa"
---


## 1 Design and Architecture of Bison

### 1.1 Domain model

![Bison domain model](diagrams/Class%20Diagram%20Domain%20Models.pdf)

The domain model of Bison represents the main concepts involved in recording and discussing wildlife observations.

The central entity is Post, which provides common properties for posts in the application. Observation, Comment and Proposal inherit from Post. An observation represents a wildlife sighting and contains information such as its text, timestamp and associated taxon. Comments allow users to discuss observations, while proposals allow users to suggest alternative taxonomic identifications.

The Author entity represents a contributor to the application and is associated with the posts they create. The Taxon entity represents the taxonomic classification associated with observations and proposals.

The Achievement entity represents rewards that authors can earn through their activity. Authors and achievements have a many-to-many relationship, since an author can earn several achievements and each achievement can be earned by multiple authors.

Bison also uses ASP.NET Core Identity for authentication. The application uses Identity users for account management, while the domain model contains the Author entity for author-related information.

### 1.2 Architecture — In the small

![Bison Architecture in the Small](diagrams/Architecture%20Diagram.pdf)

Bison is organized into three projects following an Onion-inspired architecture: Bison.Core, Bison.Infrastructure and Bison.Razor. Each project has a separate responsibility.

#### Bison.Core

The Core project contains the domain entities and view models used throughout the application. Examples of domain entities include Post, Observation, Comment, Proposal, Author, Taxon and Achievement. It also contains view models that provide data to the presentation layer.

#### Bison.Infrastructure

The Infrastructure project handles data persistence and application logic. BisonDBContext provides access to the SQLite database through Entity Framework Core and extends IdentityDbContext to support ASP.NET Core Identity.

Repositories such as PostRepository and AchievementRepository handle database operations. Services such as ObservationService and AchievementService implement application functionality and coordinate operations between repositories and other services. The project also contains supporting services for image handling and taxon filtering, as well as database initializers and EF Core migrations.

The corresponding service and repository interfaces are also defined in this project.

#### Bison.Razor

The Razor project contains the application's presentation layer, implemented using ASP.NET Core Razor Pages. It includes the page models and views, as well as the ASP.NET Core Identity pages for registration and authentication. Program.cs configures dependency injection, authentication, database access and the HTTP request pipeline. Static resources such as CSS and images are also located in this project.

#### Dependencies between projects

The project references follow the direction Bison.Razor → Bison.Infrastructure → Bison.Core. Dependency injection in Program.cs connects the services and repositories to their interfaces, allowing the presentation layer to use application functionality without directly constructing the implementations.

The separation of responsibilities makes the domain model independent of the database implementation and keeps persistence and presentation concerns in separate projects.

### 1.3 Architecture of deployed application

![Bison deployment architecture](diagrams/Deployment%20Diagram.pdf)

Bison is deployed as an ASP.NET Core application on Azure App Service. The application runs on a Linux-based App Service using the .NET 8 runtime.

The application is published from the Bison.Razor project. During the build and publish process, its project dependencies, including Bison.Infrastructure and Bison.Core, are compiled and included in the published output. This output is then deployed to Azure App Service as a single application.

Users access Bison through a web browser over HTTPS. The deployed application uses SQLite for data persistence, with the database file stored at the location specified by the BISONDBPATH environment variable.

### 1.4 User activities

![Bison User Activity Diagram](diagrams/User%20Activity%20Diagram.pdf)

Bison supports both unauthenticated visitors and authenticated users. The available functionality depends on whether the user is logged in.

#### Unauthenticated visitors

When visiting Bison, users are presented with the Public Timeline, which displays observations made by different authors. Visitors can browse the observations and filter them by taxon. Each observation displays the author's name, observation text and timestamp.

Visitors can open individual observations to view their details, including associated comments, taxonomic proposals and uploaded pictures, if available. By clicking an author's name, visitors can also access that author's timeline, which displays only observations made by that author.

Unauthenticated visitors can browse this content but cannot submit comments or taxonomic proposals.

#### Authenticated users

After logging in, users gain access to additional functionality through the navigation bar:

My Observations: Users can view their own observations and create new ones. When creating an observation, they provide observation text and select an animal taxon. They can also optionally upload a picture and select its license.

Public Observations: Users retain access to the public timeline and can browse observations made by other users.

Achievements: Users can view all seven available achievements, including their descriptions and images. Earned achievements are displayed normally, while locked achievements are greyed out and marked as locked.

About Me: Users can view their personal information and their own observations, comments and proposals. The page also provides the Forget Me functionality, which allows users to delete their account and associated contributions or retain their contributions in an anonymized form.

Logout: Users can end their authenticated session.

Authenticated users can also interact with individual observations. They can submit comments and taxonomic proposals on observations made by themselves or other users. However, uploading pictures to an existing observation is restricted to its author.

This distinction allows visitors to explore the publicly available content while requiring authentication to contribute to the application.

### 1.5 Sequence of functionality/calls through Bison

![Bison sequence diagram](diagrams/Sequence%20Diagram.pdf)

The sequence diagram illustrates how Bison handles a request from an unauthenticated visitor to load the Public Timeline.

When the user opens Bison, the browser sends an HTTP GET request to the application. ASP.NET Core forwards the request to PublicModel.OnGet(), which retrieves the taxons and the first page of observations through ObservationService.

The ObservationService communicates with PostRepository, which uses BisonDBContext to retrieve the required data from the SQLite database. The retrieved taxons and observations are then returned through the repository and service layers. The observation data is mapped to observation view models before being passed back to the page model.

Finally, the page model returns a PageResult to ASP.NET Core, which renders the response and sends the resulting HTML to the browser. The browser then displays the Public Timeline to the user.

### 1.6 Own Feature

The Achievements feature was implemented to reward user activity within Bison. It introduces seven achievements that users can earn through different actions in the application.

The six regular achievements are Blogger, Commentator, Proposer, Conversationalist, TaxonomyHelper and Photographer. The seventh achievement, Completionist, is awarded when a user has earned all six regular achievements.

#### Implementation

The feature was implemented across the existing Onion Architecture. The Core layer was extended with an Achievement entity and an AchievementViewModel record. A many-to-many relationship between Achievement and Author allows each author to earn multiple achievements.

The Infrastructure layer contains the AchievementRepository and AchievementService. The repository handles database operations, while the service handles awarding achievements, retrieving earned achievements and checking the requirements for Completionist. It also prevents authors from earning the same achievement more than once.

The existing ObservationService was extended to integrate achievement awarding with existing functionality. Creating observations, comments and proposals triggers the corresponding achievements. Additional achievements are awarded when users upload pictures or interact with observations created by other authors.

An AchievementInitializer initializes the seven predefined achievement definitions in the database. The database schema was updated through an Entity Framework Core migration.

The feature also includes an authenticated Razor Page at /Achievement. Its page model retrieves the current user's email from their authentication claims and uses the achievement service to load their progress. The page displays all seven achievements with their images, names and descriptions, marking each as either earned or locked. Locked achievements are visually distinguished through CSS styling.

#### Development and testing

The database schema was updated through an Entity Framework Core migration. 
The feature was manually tested by triggering each achievement condition, verifying Completionist and checking that duplicate achievements were not awarded. In addition, six automated service tests were implemented to verify achievement awarding, duplicate prevention, unknown achievements, Completionist and retrieval of earned and locked achievements. The Playwright end-to-end test also verifies that an authenticated user can access the Achievements page.

## 2 Process
### 2.1 Build, test, release, and deployment

![Bison CI/CD activity diagram](diagrams/Activity%20Diagram.pdf)

Bison uses GitHub Actions to automate the build, testing and deployment processes. Two separate workflows are configured in the repository.

#### Build and test workflow

The first workflow, .NET Build and Test, is triggered when code is pushed to the main branch or when a pull request targeting main is created or updated.

The workflow checks out the repository and sets up the .NET 8 SDK. It then restores the Dafny tool and its required dependencies, including Z3, and verifies the Dafny API. Dafny files are translated into C# code, generating the Bison.Razor/Generated.cs file.

After code generation, the workflow restores the test project's dependencies, builds the test project and runs the automated tests. This helps detect build errors and failing tests before changes are integrated.

#### Build and deployment workflow

The second workflow builds and deploys the ASP.NET Core application to Azure App Service. It is triggered by pushes to the main branch or manually through GitHub Actions.

The build job checks out the repository, sets up the .NET 8 SDK and builds the Bison.Razor project in Release configuration. The application is then published, including its project dependencies, and the published output is uploaded as a deployment artifact.

The deploy job runs after the build job has completed successfully. It downloads the published artifact, authenticates with Azure using the configured credentials and deploys the application to Azure.

Separating the build and deployment jobs ensures that only successfully published application output is passed to the deployment stage.

### 2.2 Team work

![Team Workflow Diagram](diagrams/Team%20Workflow%20Diagram.pdf)

The team used GitHub Projects to organize and track development tasks. Work was divided into issues covering weekly assignments, user stories, new features, deployment and code improvements. Issues were assigned to team members and tracked through the project board.

The issues were created and organized by one team member, who also handled most of the implementation work. The development workflow generally consisted of creating an issue, creating a feature branch, implementing the changes, pushing the branch to GitHub and opening a pull request. Pull requests were generally merged immediately after creation, without a separate review process.

A screenshot of the GitHub Projects board is included below to illustrate the team's task organization and progress.

![GitHub Projects board showing the team's issues and their status](images/bison_project_issues_overview.png)

### 2.3 How to make Bison work locally

#### Prerequisites

To run Bison locally, the following are required:

- Git.

- .NET 8 SDK (version 8.0.424 or a compatible later patch version).

The repository includes a global.json file that selects .NET SDK 8.0.424 with latestPatch roll-forward. All projects target .NET 8.

#### Setup

Clone the repository and navigate to its root directory:

```bash
git clone https://github.com/ITU-BDSA2026-GROUP19/Bison.git
cd Bison
```

Restore the NuGet dependencies:

```bash
dotnet restore
```

#### Running the application

Start Bison using the HTTPS launch profile:

Due to a compatibility issue between the .NET 8 SDK used by the project and the VS Code C# Dev Kit extension, the application should be started from a regular external terminal rather than through VS Code. Running the application from an external terminal avoids this issue.

```bash
dotnet run --project Bison.Razor --launch-profile https
```

The application is available at:

https://localhost:7102

The launch profile also enables HTTP on port 5273 and sets the environment to Development. The browser opens automatically when the application starts.

#### Database initialization

Bison uses SQLite as its database. By default, the database file is created as bison.db in the system's temporary directory. Alternatively, the database location can be configured through the BISONDBPATH environment variable.

When the application starts, Entity Framework Core automatically applies pending migrations and runs the DbInitializer and AchievementInitializer to populate the database with initial data.

The application prints the database path to the console during startup.

#### Authentication

Bison uses ASP.NET Core Identity for account registration and email/password login. Users can register their own accounts and log in without configuring GitHub OAuth.

GitHub login is an optional authentication method. To enable it locally, a developer must create their own GitHub OAuth application and configure its client ID and client secret using ASP.NET Core User Secrets.

The local OAuth application must use https://localhost:7102/signin-github as its authorization callback URL. The credentials are stored outside the repository and are not required for normal email/password authentication.

### 2.4 How to run test suite locally
To run the tests locally, the same prerequisites are needed as in 2.3 (Git, and .NET 8 SDK).
Nothing else is needed, because the tests create their own databases.

Run these two commands in the terminal of the repository root:

```
dotnet restore 
Bison.Razor.Tests/Bison.Razor.Tests.csproj
```

```
dotnet test 
Bison.Razor.Tests/Bison.Razor.Tests.csproj
```

The automated test suite is located in the Bison.Razor.Tests project. It contains unit tests, repository tests, integration tests and browser-based end-to-end tests.

Due to a compatibility issue between the .NET 8 SDK used by the project and the VS Code C# Dev Kit extension, the test suite should be executed from a regular external terminal rather than through VS Code.

To execute the tests, navigate to the repository root and run:

```bash
dotnet test Bison.Razor.Tests
```

The test suite includes:

Unit tests for taxon filtering and achievement functionality.

Repository tests verifying database persistence.

Integration tests covering timelines and observation details.

Playwright end-to-end tests that register a user, create an observation and verify that it is stored in the database with the correct author.

Accessibility testing using axe-core within the Playwright test.

The Playwright test also verifies that an authenticated user can access the Achievements page. The accessibility scan checks the application for accessibility violations.

The test suite currently contains 22 automated tests.

## 3 Ethics
### 3.1 License

Bison is released under the MIT License. This is a permissive open-source license that allows others to use, modify, distribute and sublicense the software, including for commercial purposes. The main condition is that the copyright notice and license text must be included in copies or substantial portions of the software.

The license also states that the software is provided without warranty and limits the authors' liability.

### 3.2 LLMs, ChatGPT, CoPilot, and others

ChatGPT was used as a supplementary tool during development. It helped (Yunus) explain Dafny syntax and concepts when working with the Dafny-related parts of the project. It was also used for assistance with terminal commands, including understanding and executing development-related tasks.

ChatGPT was used as a learning and support tool rather than as a replacement for understanding or implementing the project.
