FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
COPY . /build
WORKDIR /build
RUN dotnet restore
RUN dotnet publish . -c Release -o /BAServiceHost --no-restore
FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /BAServiceHost
COPY --from=build /BAServiceHost .
ENTRYPOINT ./BAServiceHost
