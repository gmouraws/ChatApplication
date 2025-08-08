# Chat Application

A real-time chat application built with .NET 8, featuring stock quote integration, multiple chat rooms, and a decoupled bot architecture using RabbitMQ.

## Features

### Core Features
- **User Authentication**: Secure registration and login using ASP.NET Identity and JWT tokens
- **Real-time Chat**: Instant messaging using SignalR for real-time communication
- **Multiple Chat Rooms**: Users can create and join different chat rooms
- **Stock Quote Integration**: Get real-time stock quotes using `/stock=SYMBOL` commands
- **Decoupled Bot Architecture**: Stock bot runs as a separate service using RabbitMQ for communication
- **Message History**: View the last 50 messages in each chat room
- **Responsive Design**: Simple, clean interface that works on desktop and mobile

### Technical Features
- **Clean Architecture**: Separation of concerns with Core, Infrastructure, and API layers
- **Entity Framework Core**: Database operations with SQL Server
- **RabbitMQ Integration**: Message broker for bot communication
- **Docker Support**: Complete containerization with Docker Compose
- **Unit Testing**: Comprehensive test coverage using xUnit
- **Health Checks**: Built-in health monitoring for all services

## Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend      │    │   Chat API      │    │   Stock Bot     │
│   (HTML/JS)     │◄──►│   (.NET 8)      │    │   (.NET 8)      │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                │                        │
                                ▼                        ▼
                       ┌─────────────────┐    ┌─────────────────┐
                       │   SQL Server    │    │   RabbitMQ      │
                       │   (Database)    │    │   (Message      │
                       │                 │    │    Broker)      │
                       └─────────────────┘    └─────────────────┘
```

## Technology Stack

- **Backend**: .NET 8, ASP.NET Core, SignalR
- **Database**: SQL Server 2022
- **Message Broker**: RabbitMQ 3.12
- **Frontend**: HTML5, CSS3, JavaScript (Vanilla)
- **Authentication**: ASP.NET Identity, JWT
- **ORM**: Entity Framework Core 8
- **Testing**: xUnit, Moq
- **Containerization**: Docker, Docker Compose
- **Reverse Proxy**: Nginx

## Quick Start

### Prerequisites
- Docker and Docker Compose
- .NET 8 SDK (for development)
- Git

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd ChatApplication
   ```

2. **Run setup script**
   ```bash
   ./scripts/setup.sh
   ```

3. **Start the application**
   ```bash
   ./scripts/run.sh
   ```

4. **Access the application**
   - Frontend: http://localhost
   - API: http://localhost:5000
   - RabbitMQ Management: http://localhost:15672 (guest/guest)

### Stopping the Application
```bash
./scripts/stop.sh
```

## Usage

### Getting Started
1. Open http://localhost in your browser
2. Register a new account or login with existing credentials
3. Join the "General" chat room or create a new one
4. Start chatting with other users

### Stock Commands
To get stock quotes, use the following format in any chat room:
```
/stock=AAPL.US
/stock=GOOGL.US
/stock=MSFT.US
```

The bot will respond with the current stock price in the format:
```
AAPL.US quote is $150.25 per share
```

### Creating Chat Rooms
1. Click the "+" button next to "Chat Rooms"
2. Enter a room name and optional description
3. Click "Create Room"
4. The new room will appear in your room list

## Development

### Project Structure
```
ChatApplication/
├── src/
│   ├── ChatApplication.Api/          # Web API and SignalR Hub
│   ├── ChatApplication.Core/         # Domain models and interfaces
│   ├── ChatApplication.Infrastructure/ # Data access and services
│   ├── ChatApplication.Bot/          # Stock quote bot service
│   └── ChatApplication.Web/          # Frontend application
├── tests/
│   ├── ChatApplication.Tests.Unit/   # Unit tests
│   └── ChatApplication.Tests.Integration/ # Integration tests
├── docker/                           # Docker configuration
├── scripts/                          # Setup and run scripts
└── docs/                            # Additional documentation
```

### Running in Development Mode

1. **Start dependencies**
   ```bash
   cd docker
   docker-compose up -d sqlserver rabbitmq
   ```

2. **Run the API**
   ```bash
   cd src/ChatApplication.Api
   dotnet run
   ```

3. **Run the Bot**
   ```bash
   cd src/ChatApplication.Bot
   dotnet run
   ```

4. **Serve the Frontend**
   ```bash
   cd src/ChatApplication.Web
   # Use any static file server, e.g., Python's http.server
   python -m http.server 8080
   ```

### Running Tests
```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Database Migrations
```bash
cd src/ChatApplication.Api
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

## API Documentation

### Authentication Endpoints
- `POST /api/auth/register` - Register a new user
- `POST /api/auth/login` - Login user
- `POST /api/auth/logout` - Logout user

### Chat Room Endpoints
- `GET /api/chatrooms` - Get all chat rooms
- `GET /api/chatrooms/{id}` - Get specific chat room
- `POST /api/chatrooms` - Create new chat room
- `POST /api/chatrooms/{id}/join` - Join chat room
- `POST /api/chatrooms/{id}/leave` - Leave chat room

### SignalR Hub
- **Hub URL**: `/chathub`
- **Methods**:
  - `JoinChatRoom(roomId)` - Join a chat room
  - `LeaveChatRoom(roomId)` - Leave a chat room
  - `SendMessage(messageDto)` - Send a message
  - `GetRecentMessages(roomId, count)` - Get recent messages

## Configuration

### Environment Variables
- `ConnectionStrings__DefaultConnection` - SQL Server connection string
- `ConnectionStrings__RabbitMQ` - RabbitMQ host
- `Jwt__Key` - JWT signing key
- `Jwt__Issuer` - JWT issuer
- `Jwt__Audience` - JWT audience
- `RabbitMQ__Username` - RabbitMQ username
- `RabbitMQ__Password` - RabbitMQ password
- `RabbitMQ__Port` - RabbitMQ port

### Default Configuration
The application comes with sensible defaults for development:
- SQL Server: `localhost:1433` with SA authentication
- RabbitMQ: `localhost:5672` with guest/guest credentials
- JWT: Development key (change in production)

## Deployment

### Production Deployment
1. Update environment variables in `docker-compose.yml`
2. Change default passwords and JWT keys
3. Configure SSL certificates for HTTPS
4. Set up proper logging and monitoring
5. Configure backup strategies for the database

### Security Considerations
- Change default passwords in production
- Use strong JWT signing keys
- Enable HTTPS
- Configure proper CORS policies
- Implement rate limiting
- Set up proper logging and monitoring

## Troubleshooting

### Common Issues

**Services not starting**
- Check if ports 80, 1433, 5000, 5672, 15672 are available
- Ensure Docker has enough memory allocated
- Check Docker logs: `docker-compose logs`

**Database connection issues**
- Wait for SQL Server to fully start (can take 30-60 seconds)
- Check connection string configuration
- Verify SQL Server container health

**RabbitMQ connection issues**
- Ensure RabbitMQ container is healthy
- Check RabbitMQ management interface at http://localhost:15672
- Verify credentials and port configuration

**Stock quotes not working**
- Check bot container logs: `docker-compose logs stockbot`
- Verify RabbitMQ connectivity
- Ensure external API (stooq.com) is accessible

### Logs
```bash
# View all logs
docker-compose logs

# View specific service logs
docker-compose logs chatapi
docker-compose logs stockbot
docker-compose logs rabbitmq
docker-compose logs sqlserver

# Follow logs in real-time
docker-compose logs -f
```