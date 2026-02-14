FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Shared/MoneyFellows.Shared.Kernel/MoneyFellows.Shared.Kernel.csproj", "src/Shared/MoneyFellows.Shared.Kernel/"]
COPY ["src/Shared/MoneyFellows.Shared.Contracts/MoneyFellows.Shared.Contracts.csproj", "src/Shared/MoneyFellows.Shared.Contracts/"]
COPY ["src/TransactionsService/MoneyFellows.Transactions.Domain/MoneyFellows.Transactions.Domain.csproj", "src/TransactionsService/MoneyFellows.Transactions.Domain/"]
COPY ["src/TransactionsService/MoneyFellows.Transactions.Application/MoneyFellows.Transactions.Application.csproj", "src/TransactionsService/MoneyFellows.Transactions.Application/"]
COPY ["src/TransactionsService/MoneyFellows.Transactions.Infrastructure/MoneyFellows.Transactions.Infrastructure.csproj", "src/TransactionsService/MoneyFellows.Transactions.Infrastructure/"]
COPY ["src/TransactionsService/MoneyFellows.Transactions.Api/MoneyFellows.Transactions.Api.csproj", "src/TransactionsService/MoneyFellows.Transactions.Api/"]
RUN dotnet restore "src/TransactionsService/MoneyFellows.Transactions.Api/MoneyFellows.Transactions.Api.csproj"

COPY src/ src/
WORKDIR "/src/src/TransactionsService/MoneyFellows.Transactions.Api"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MoneyFellows.Transactions.Api.dll"]
