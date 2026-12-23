FROM golang:1.26-alpine AS build
WORKDIR /src
COPY main.go .
RUN CGO_ENABLED=0 go build -o /mock main.go

FROM alpine:3.22
COPY --from=build /mock /mock
USER 65534
ENTRYPOINT ["/mock"]
