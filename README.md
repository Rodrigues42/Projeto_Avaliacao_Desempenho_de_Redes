# Avaliação e Desempenho de Redes - Pipeline IoT

Este projeto é uma simulação de um sistema de ingestão de dados para dispositivos IoT (Internet of Things) utilizando uma arquitetura baseada em mensageria com o **RabbitMQ**. O objetivo principal é demonstrar na prática os conceitos de **Produção de Dados, Enfileiramento, Gargalos de Processamento e Latência**, fundamentais para a disciplina de Avaliação e Desempenho de Redes (UFABC).

## 🚀 Arquitetura do Sistema

O sistema é comporto por três serviços principais conteinerizados em Docker, conectados pela rede isolada `iot_network`:

1.  **Gateway (API / Produtor):**
    *   **Função:** Uma Minimal API em `.NET 9` que recebe os logs disparados pelos dispositivos IoT através de requisições HTTP POST.
    *   **Ação:** Ao receber um log, o Gateway anota instantaneamente a data local (`GatewayTimestamp`), transforma o conteúdo em um JSON (array de bytes UTF-8) e publica a mensagem diretamente em uma fila do RabbitMQ chamada `iot_logs`.
    *   **Porta:** `5000` (mapeada da `8080`)

2.  **RabbitMQ (Message Broker / Fila):**
    *   **Função:** Servir de intermediário (Buffer) entre a coleta dos dados e o processamento deles. Isso previne que a API saia do ar caso haja um pique extremo de tráfego de dados.
    *   **Interface Administrativa:** O container inclui a _Management UI_ que traz visualizações gráficas da fila "engordando" ou sendo drenada.
    *   **Portas:** `5672` (Comunicação - AMQP) e `15672` (Painel Web UI).

3.  **Consumer (Worker Service / Trabalhador):**
    *   **Função:** Um serviço persistente em `.NET 9` que escuta e "drena" a fila `iot_logs`. 
    *   **Gargalo Proposital e Cálculo de Latência:** O consumidor tem duas grandes características para simular cenários de estudo de desempenho de redes:
        *   Ao processar o log, o consumer faz um *Sleep* (`Task.Delay(50)`) para emular o tempo de transação no banco de dados.
        *   Toda a aplicação sofre uma forte restrição de recursos do sistema hospedeiro via Docker Compose (Apenas 0.5 CPU e 256MB de RAM).
        *   **Atraso (Latency):** Ao final do processo, ele calcula o atraso milissegundos utilizando o `DeviceTimestamp` inicial contra a hora efetiva de processamento.

---

## 🛠 Tecnologias Utilizadas

*   **Linguagem & Framework:** C# - .NET 9.0 SDK, Minimal APIs, BackgroundServices
*   **Mensageria:** RabbitMQ (`rabbitmq:3-management-alpine` e `RabbitMQ.Client` versão 6.x)
*   **Containerização:** Docker e Docker Compose

---

## ⚙️ Como Executar

### Pré-requisitos
Certifique-se de que o **Docker Desktop** ou o seu **Daemon do Docker** (e integração com o WSL, se utilizar Windows) esteja rodando em sua máquina.

### Start do Projeto
No terminal, entre na raiz do projeto (onde está o arquivo `docker-compose.yml`) e rode:

```bash
docker compose up --build
```

O ambiente irá realizar o build das imagens `.NET` e orquestrar os três containers considerando uma regra de reinício automático em caso de falha sistêmica (Race Condition do RabbitMQ).

Para desligar e limpar o ambiente:
```bash
docker compose down
```

---

## 📡 Como Testar

Após visualizar os *logs* confirmando que o Gateway em `.NET` está escutando o tráfego e que o RabbitMQ está de pé, vocé pode começar a despachar suas métricas.

Use qualquer ferramenta de requisição de API (como o Postman, Insomnia ou via `curl`).

### Exemplo via `cURL`:
```bash
curl -X POST "http://localhost:5000/api/logs" \
-H "Content-Type: application/json" \
-d '{
  "DeviceId": 101,
  "DeviceTimestamp": "2026-04-01T23:45:00Z",
  "Payload": "Temperatura = 24.5C"
}'
```

---

## ⏱️ Visualizando o Desempenho e Coletando Relatórios

* **No Terminal (Consumer Logs):** Assim que você der o POST na API, o Worker irá logar (Exemplo: *"Processado. Atraso total: 104.3 ms"*). Se você rodar um software de estresse que envie dezenas de mensagens numa rajada, verá que esse Delay aumentará exponencialmente devido a restrição de CPU e o *Task.Delay()*, ativando a formação da fila.
* **Painel do RabbitMQ:** Em caso de testes de carga e desempenho de rede, abra no navegador `http://localhost:15672/` utilizando as credencias `guest` / `guest`. Navegue até a abra **Queues** e acompanhe o gráfico em tempo real para visualizar o ritmo das mensagens entrando (Publish) vs as sendo tratadas (Ack).

Para o trabalho de relatório final da disciplina, o trecho destacado no `Worker.cs` poderá ser alterado para salvar um `.csv` para facilitar a manipulação matemática.
