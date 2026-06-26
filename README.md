# C-BRAIN Backend API Service
![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)

Backend application and orchestration layer for the C-BRAIN InsightEngine platform.

This repository provides APIs, workflow orchestration, project management, file handling, knowledge graph integration, and communication between platform services.

## Overview

The C-BRAIN Backend API Service acts as the central application layer within the InsightEngine platform. It coordinates interactions between users, AI workflows, knowledge graph services, and supporting infrastructure.

The service exposes REST APIs for managing projects, conversations, workflows, files, preferences, and platform resources while integrating with the AI and User Service repositories.

## System Context

This repository is one of four core services that comprise the InsightEngine platform:

* **User Service (`C-brAIn-InsightEngine-user-service`)** — authentication, authorization, and identity management
* **Backend API Service (`C-brAIn-InsightEngine-api` - this repository)** — application backend, orchestration, and integrations
* **AI Service (`C-brAIn-InsightEngine-ai`)** — scientific reasoning, retrieval, and hypothesis evaluation
* **Web Frontend (`C-brAIn-InsightEngine-web`)** — user-facing application and research workspace

Together these services provide a platform for biomedical research, literature exploration, knowledge graph analysis, and AI-assisted scientific workflows.

## Governance and Origin

This project is part of the InsightEngine platform, a multi-service system for biomedical research and AI-assisted scientific workflows.

The platform was initiated and funded through the Consortium for Biomedical Research & AI in Neurodegeneration (C-BRAIN) and developed through a collaboration between Arti Analytics Inc., 387Labs, and collaborating academic researchers and research institutions.

This repository provides the backend application layer responsible for workflow orchestration, data management, integrations, and API access across the broader platform.

## Key Features

### Conversation Management

* Chat session management
* Message persistence and retrieval
* Conversation summaries
* Context-aware workflows

### Project Management

* Project organization
* Resource grouping
* Workflow association
* Metadata management

### File Management

* File upload and retrieval
* Attachment support
* Storage abstraction
* Metadata tracking

### Knowledge Integration

* Knowledge graph service integration
* Retrieval support for AI workflows
* Structured data access
* Research resource management

### Workflow Support

* Preconfigured workflows
* Workflow execution management
* Service-to-service orchestration
* Integration with AI reasoning services

### Platform Services

* JWT authentication support
* SignalR real-time communication
* OpenAPI/Swagger documentation
* Structured logging

## Technology Stack

* ASP.NET Core
* Entity Framework Core
* PostgreSQL
* SignalR
* Swagger / OpenAPI
* Serilog
* Docker

## Repository Structure

```text
c-brain-api/
├── Application/
├── Controllers/
├── Domain/
├── DTOs/
├── Infrastructure/
├── Migrations/
├── Properties/
├── SignalR/
├── C-brainTests/
└── Config/
```

## Prerequisites

* .NET SDK
* PostgreSQL
* Docker (optional)

## Installation

### Clone the repository

```bash
git clone <repository-url>
cd C-brAIn-InsightEngine-api
```

### Restore dependencies

```bash
dotnet restore
```

### Configure settings

Create an environment-specific configuration file or configure values through environment variables.

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=your_database;Username=your_username;Password=your_password;"
  },
  "Jwt": {
    "Key": "your-secret-key",
    "Issuer": "cbrain-api",
    "Audience": "cbrain-client"
  },
  "AiService": {
    "BaseUrl": "http://localhost:5001"
  },
  "KnowledgeGraphService": {
    "BaseUrl": "http://localhost:5002"
  }
}
```

### Apply database migrations

```bash
dotnet ef database update
```

### Run the application

```bash
dotnet run
```

Swagger UI will be available at:

```text
https://localhost:7000/swagger
```

## Configuration

Configuration can be supplied through:

* `appsettings.json`
* `appsettings.{Environment}.json`
* Environment variables
* User Secrets (for local development)

Typical configuration areas include:

* Database connections
* JWT authentication settings
* Storage configuration
* AI service endpoints
* Knowledge graph service endpoints
* Logging configuration

## API Documentation

Interactive API documentation is available through Swagger:

```text
https://localhost:7000/swagger
```

The available endpoints and request schemas can be explored directly through the Swagger UI.

## Database

The application uses PostgreSQL through Entity Framework Core.

Database schema changes are managed through migrations:

```bash
dotnet ef migrations add MigrationName
dotnet ef database update
```

## Real-Time Communication

SignalR is used to support real-time communication between clients and platform services where required.

## Logging

Structured logging is provided through Serilog.

Logging behavior can be configured through application settings and environment-specific configuration files.

## Deployment

The application can be deployed locally or in cloud environments using containers.

Build the Docker image:

```bash
docker build -t c-brain-api .
```

Run the container:

```bash
docker run -p 7000:7000 c-brain-api
```

## Testing

Validation is currently performed through:

* Swagger/OpenAPI endpoint testing
* Integration testing against dependent platform services
* Manual verification of workflows and service interactions

## Contributing

Contributions are welcome.

Recommended workflow:

1. Fork the repository
2. Create a feature branch
3. Make focused changes
4. Update documentation when necessary
5. Open a pull request describing the change

Please keep changes well scoped and document any new configuration requirements.

## License

This project is licensed under the Apache License 2.0.

See the LICENSE file for the full license text.

## Support

For issues, questions, or feature requests, please open a GitHub issue in this repository.
