FROM node:24-alpine AS build

WORKDIR /app

COPY flash-cards-fe/package*.json ./

RUN npm ci

COPY flash-cards-fe/ .

COPY VERSION /VERSION

RUN npm run build -- --configuration production

FROM nginx:stable-alpine

COPY flash-cards-fe/nginx.conf /etc/nginx/conf.d/default.conf

COPY THIRD_PARTY_NOTICES.md /usr/share/nginx/html/
COPY licenses/ /usr/share/nginx/html/licenses/

COPY --from=build /app/dist/flash-cards-fe/browser \
	/usr/share/nginx/html

EXPOSE 8080
