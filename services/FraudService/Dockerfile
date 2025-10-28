# build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
# chỉ copy project fraudservice vào /src/app
COPY services/FraudService/ ./app/
WORKDIR /src/app
RUN dotnet publish -c Release -o /out /p:UseAppHost=false

# runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
# binary
COPY --from=build /out ./
# model & metadata (nằm trong thư mục FraudService)
COPY services/FraudService/fraud_detection_model.onnx /app/fraud_detection_model.onnx
COPY services/FraudService/metadata.json           /app/metadata.json

ENV DOTNET_EnableDiagnostics=0
EXPOSE 8080
ENTRYPOINT ["dotnet", "FraudService.dll"]
