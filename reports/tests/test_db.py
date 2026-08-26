from app.db import _configure_connection


class FakeConnection:
    def __init__(self) -> None:
        self.statements: list[str] = []
        self.committed = False

    def execute(self, statement: str) -> None:
        self.statements.append(statement)

    def commit(self) -> None:
        self.committed = True


def test_configura_timeouts_despues_de_conectar() -> None:
    connection = FakeConnection()

    _configure_connection(connection)

    assert connection.statements == [
        "SET statement_timeout TO '30s'",
        "SET lock_timeout TO '5s'",
    ]
    assert connection.committed
