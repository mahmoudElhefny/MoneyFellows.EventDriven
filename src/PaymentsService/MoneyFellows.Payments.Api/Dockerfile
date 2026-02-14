FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Shared/MoneyFellows.Shared.Kernel/MoneyFellows.Shared.Kernel.csproj", "src/Shared/MoneyFellows.Shared.Kernel/"]
COPY ["src/Shared/MoneyFellows.Shared.Contracts/MoneyFellows.Shared.Contracts.csproj", "src/Shared/MoneyFellows.Shared.Contracts/"]
COPY ["src/PaymentsService/MoneyFellows.Payments.Domain/MoneyFellows.Payments.Domain.csproj", "src/PaymentsService/MoneyFellows.Payments.Domain/"]
COPY ["src/PaymentsService/MoneyFellows.Payments.Application/MoneyFellows.Payments.Application.csproj", "src/PaymentsService/MoneyFellows.Payments.Application/"]
COPY ["src/PaymentsService/MoneyFellows.Payments.Infrastructure/MoneyFellows.Payments.Infrastructure.csproj", "src/PaymentsService/MoneyFellows.Payments.Infrastructure/"]
COPY ["src/PaymentsService/MoneyFellows.Payments.Api/MoneyFellows.Payments.Api.csproj", "src/PaymentsService/MoneyFellows.Payments.Api/"]
RUN dotnet restore "src/PaymentsService/MoneyFellows.Payments.Api/MoneyFellows.Payments.Api.csproj"

COPY src/ src/
WORKDIR "/src/src/PaymentsService/MoneyFellows.Payments.Api"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MoneyFellows.Payments.Api.dll"]
