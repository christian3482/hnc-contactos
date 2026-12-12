import { useEffect, useState } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { api } from '../api.js';

export default function Detalle() {
  const { id } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const [c, setC] = useState(null);
  const [error, setError] = useState('');

  useEffect(() => {
    api.get(`/api/contactos/${id}`).then(setC).catch((e) => setError(e.status === 404 ? 'Contacto no encontrado.' : e.message));
  }, [id]);

  async function eliminar() {
    if (!window.confirm(`¿Eliminar a ${c.nombres} ${c.apellidos}? Se borrarán también sus teléfonos, correos y foto.`)) return;
    try {
      await api.del(`/api/contactos/${id}`);
      navigate('/', { replace: true });
    } catch (e) {
      setError(e.message);
    }
  }

  if (error) return <><div className="alert alert-error" role="alert">{error}</div><Link to="/">&larr; Volver a la lista</Link></>;
  if (!c) return <p className="muted">Cargando…</p>;

  return (
    <>
      {location.state?.ok && <div className="alert alert-ok" role="status">{location.state.ok}</div>}
      <div className="page-head">
        <h1>{c.nombres} {c.apellidos}</h1>
        <div className="actions">
          <Link className="btn btn-outline" to={`/contactos/${c.id}/editar`}>Editar</Link>
          <button className="btn btn-danger" onClick={eliminar}>Eliminar</button>
        </div>
      </div>

      <div className="card detail">
        <div>
          {c.fotoUrl
            ? <img className="photo" src={c.fotoUrl} alt={`Foto de ${c.nombres}`} />
            : <div className="photo photo-empty">Sin foto</div>}
        </div>
        <dl>
          <dt>Nombres</dt><dd>{c.nombres}</dd>
          <dt>Apellidos</dt><dd>{c.apellidos}</dd>
          <dt>DNI</dt><dd>{c.dni}</dd>
          <dt>Teléfonos</dt>
          <dd>{c.telefonos.length ? <ul className="plain">{c.telefonos.map((t) => <li key={t}>{t}</li>)}</ul> : <span className="muted">—</span>}</dd>
          <dt>Correos</dt>
          <dd>{c.correos.length ? <ul className="plain">{c.correos.map((m) => <li key={m}>{m}</li>)}</ul> : <span className="muted">—</span>}</dd>
          <dt>Registrado</dt><dd>{new Date(/Z$/.test(c.creadoUtc) ? c.creadoUtc : c.creadoUtc + 'Z').toLocaleString('es-PE')}</dd>
        </dl>
      </div>
      <p><Link to="/">&larr; Volver a la lista</Link></p>
    </>
  );
}
