FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY flash-cards-be/ ./

COPY VERSION /VERSION

RUN dotnet restore "src/FlashCards.Api/FlashCards.Api.csproj"

RUN dotnet publish "src/FlashCards.Api/FlashCards.Api.csproj" \
	-c Release \
	-o /app/publish \
	--no-restore \
	/p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .

RUN mkdir -p /data \
	&& chown "$APP_UID:$APP_UID" /data

ENV ASPNETCORE_URLS=http://+:8080

COPY THIRD_PARTY_NOTICES.md /app/
COPY licenses/ /app/licenses

USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["dotnet", "FlashCards.Api.dll"]
