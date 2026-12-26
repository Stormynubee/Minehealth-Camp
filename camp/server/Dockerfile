FROM python:3.13-slim
WORKDIR /srv
RUN mkdir /data && chown 65532:65532 /data
COPY relay.py /srv/relay.py
USER 65532:65532
ENV CAMP_DB=/data/camp.sqlite BIND=0.0.0.0 PORT=8080
EXPOSE 8080
CMD ["python","relay.py"]
