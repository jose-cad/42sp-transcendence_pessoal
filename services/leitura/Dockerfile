FROM python:3.13.18-slim-trixie
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY leitura/ leitura/
RUN useradd --system leitura
USER leitura
CMD ["python", "-m", "leitura"]
