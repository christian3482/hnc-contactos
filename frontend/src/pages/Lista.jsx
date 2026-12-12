import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api.js';

export default function Lista() {
  const [q, setQ] = useState('');
  const [busqueda, setBusqueda] = useState('');
  const [items, setItems] = useState(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let vigente = true;
    setError('');
    api.get('/api/contactos?q=' + encodeURIComponent(busqueda))
      .then((d) => vigente && setItems(d))
      .catch((e) => vigente && setError(e.message));
    return () => { vigente = false; };
  }, [busqueda]);

  function onSubmit(e) {
    e.preventDefault();
    setBusqueda(q.trim());
  }

  return (
    <>
      <div className="page-head">
        <h1>Contactos</h1>
        <Link className="btn btn-primary" to="/contactos/nuevo">Nuevo contacto</Link>
      </div>

      <form className="search" onSubmit={onSubmit}>
        <input type="search" className="input" maxLength={80} value={q}
          onChange={(e) => setQ(e.target.value)}
          placeholder="Buscar por nombre, DNI, teléfono o correo" />
        <button type="submit" className="btn btn-outline">Buscar</button>
        {busqueda && (
          <button type="button" className="btn btn-link" onClick={() => { setQ(''); setBusqueda(''); }}>Limpiar</button>
        )}
      </form>

      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {items === null && !error && <p className="muted">Cargando…</p>}

      {items && items.length === 0 && (
        <div className="card empty">
          <p>{busqueda ? 'No se encontraron contactos para esa búsqueda.' : 'Aún no tienes contactos. Crea el primero.'}</p>
        </div>
      )}

      {items && items.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr><th></th><th>Nombre</th><th>DNI</th><th>Teléfonos</th><th>Correos</th><th></th></tr>
              </thead>
              <tbody>
                {items.map((c) => (
                  <tr key={c.id}>
                    <td>
                      {c.fotoUrl
                        ? <img className="thumb" src={c.fotoUrl} alt={`Foto de ${c.nombres}`} />
                        : <span className="thumb thumb-empty">{c.nombres[0]}</span>}
                    </td>
                    <td><Link to={`/contactos/${c.id}`}>{c.apellidos}, {c.nombres}</Link></td>
                    <td>{c.dni}</td>
                    <td>{c.telefonos.join(', ')}</td>
                    <td>{c.correos.join(', ')}</td>
                    <td>
                      <div className="actions">
                        <Link className="btn btn-outline btn-sm" to={`/contactos/${c.id}/editar`}>Editar</Link>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="muted small">Mostrando {items.length} contacto(s).</p>
        </>
      )}
    </>
  );
}
